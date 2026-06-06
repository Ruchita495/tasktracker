// ============================================================
//  Controllers/ProjectsController.cs
//  FIXES: try/catch on all endpoints, null checks, clear errors
// ============================================================

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TaskTracker.API.Data;
using TaskTracker.API.Models;

namespace TaskTracker.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ProjectsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ILogger<ProjectsController> _logger;

    public ProjectsController(AppDbContext db, ILogger<ProjectsController> logger)
    {
        _db     = db;
        _logger = logger;
    }

    private int CurrentUserId =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> GetProjects()
    {
        try
        {
            var projects = await _db.Projects
                .Where(p => !p.IsArchived)
                .Select(p => new {
                    p.ProjectId,
                    p.Name,
                    p.Description,
                    TaskCount = p.Tasks.Count
                })
                .ToListAsync();
            return Ok(projects);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching projects");
            return StatusCode(500, new { message = $"Failed to load projects: {ex.Message}" });
        }
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetProject(int id)
    {
        try
        {
            var project = await _db.Projects
                .Include(p => p.Owner)
                .Include(p => p.Tasks)
                .FirstOrDefaultAsync(p => p.ProjectId == id);

            if (project == null)
                return NotFound(new { message = $"Project #{id} not found." });

            return Ok(new
            {
                project.ProjectId,
                project.Name,
                project.Description,
                project.CreatedAt,
                owner       = new { project.Owner.UserId, project.Owner.FullName },
                taskSummary = new
                {
                    total      = project.Tasks.Count,
                    open       = project.Tasks.Count(t => t.Status == "Open"),
                    inProgress = project.Tasks.Count(t => t.Status == "In Progress"),
                    done       = project.Tasks.Count(t => t.Status == "Done")
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching project {Id}", id);
            return StatusCode(500, new { message = $"Failed to load project: {ex.Message}" });
        }
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateProject([FromBody] CreateProjectRequest? req)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.Name))
            return BadRequest(new { message = "Project name is required." });

        try
        {
            var project = new Project
            {
                Name        = req.Name.Trim(),
                Description = req.Description?.Trim(),
                OwnerId     = CurrentUserId
            };

            _db.Projects.Add(project);
            await _db.SaveChangesAsync();

            return CreatedAtAction(nameof(GetProject), new { id = project.ProjectId },
                new { project.ProjectId, project.Name });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating project");
            return StatusCode(500, new { message = $"Failed to create project: {ex.Message}" });
        }
    }
}

public record CreateProjectRequest(string Name, string? Description);
