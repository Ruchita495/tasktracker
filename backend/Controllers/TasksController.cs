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
public class TasksController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ILogger<TasksController> _logger;

    public TasksController(AppDbContext db, ILogger<TasksController> logger)
    {
        _db     = db;
        _logger = logger;
    }

    private int CurrentUserId =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private record TaskDto(
        int TaskId,
        string Title,
        string Status,
        string Priority,
        string AssignedTo,
        string Project,
        DateTime? DueDate,
        DateTime UpdatedAt);

    public record CreateTaskRequest(
        int ProjectId,
        string Title,
        string? Description,
        string? Priority,
        int? AssignedToId,
        DateTime? DueDate);

    public record UpdateTaskRequest(
        string? Status,
        string? Priority,
        string? Title,
        string? Description,
        DateTime? DueDate,
        int? AssignedToId);

    public record AddCommentRequest(string Body);

    // GET /api/tasks
    [HttpGet]
    public async Task<IActionResult> GetTasks(
        [FromQuery] int?    projectId,
        [FromQuery] string? status,
        [FromQuery] string? priority,
        [FromQuery] int?    assignedToMe)
    {
        try
        {
            var query = _db.Tasks
                .Include(t => t.AssignedTo)
                .Include(t => t.Project)
                .AsQueryable();

            if (projectId.HasValue)       query = query.Where(t => t.ProjectId    == projectId.Value);
            if (!string.IsNullOrEmpty(status))   query = query.Where(t => t.Status      == status);
            if (!string.IsNullOrEmpty(priority)) query = query.Where(t => t.Priority    == priority);
            if (assignedToMe == 1)        query = query.Where(t => t.AssignedToId == CurrentUserId);

            var tasks = await query
                .OrderByDescending(t => t.UpdatedAt)
                .Select(t => new TaskDto(
                    t.TaskId, t.Title, t.Status, t.Priority,
                    t.AssignedTo != null ? t.AssignedTo.FullName : "Unassigned",
                    t.Project.Name, t.DueDate, t.UpdatedAt))
                .ToListAsync();

            return Ok(tasks);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching tasks");
            return StatusCode(500, new { message = $"Failed to load tasks: {ex.Message}" });
        }
    }

    // GET /api/tasks/5
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetTask(int id)
    {
        try
        {
            var task = await _db.Tasks
                .Include(t => t.AssignedTo)
                .Include(t => t.CreatedBy)
                .Include(t => t.Project)
                .Include(t => t.Comments).ThenInclude(c => c.Author)
                .Include(t => t.AuditLogs).ThenInclude(a => a.ChangedBy)
                .FirstOrDefaultAsync(t => t.TaskId == id);

            if (task == null)
                return NotFound(new { message = $"Task #{id} not found." });

            return Ok(new
            {
                task.TaskId, task.Title, task.Description,
                task.Status, task.Priority, task.DueDate,
                task.CreatedAt, task.UpdatedAt,
                project    = new { task.Project.ProjectId, task.Project.Name },
                assignedTo = task.AssignedTo == null ? null
                    : new { task.AssignedTo.UserId, task.AssignedTo.FullName },
                createdBy  = new { task.CreatedBy.UserId, task.CreatedBy.FullName },
                comments   = task.Comments
                    .OrderBy(c => c.CreatedAt)
                    .Select(c => new { c.CommentId, author = c.Author.FullName, c.Body, c.CreatedAt }),
                history    = task.AuditLogs
                    .OrderByDescending(a => a.ChangedAt)
                    .Select(a => new { a.FieldName, a.OldValue, a.NewValue,
                        changedBy = a.ChangedBy.FullName, a.ChangedAt })
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching task {Id}", id);
            return StatusCode(500, new { message = $"Failed to load task: {ex.Message}" });
        }
    }

    // POST /api/tasks
    [HttpPost]
    public async Task<IActionResult> CreateTask([FromBody] CreateTaskRequest? req)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.Title))
            return BadRequest(new { message = "Title is required." });

        try
        {
            if (!await _db.Projects.AnyAsync(p => p.ProjectId == req.ProjectId))
                return BadRequest(new { message = $"Project #{req.ProjectId} not found." });

            var task = new TaskItem
            {
                ProjectId    = req.ProjectId,
                Title        = req.Title.Trim(),
                Description  = req.Description?.Trim(),
                Priority     = req.Priority ?? "Medium",
                AssignedToId = req.AssignedToId,
                DueDate      = req.DueDate,
                CreatedById  = CurrentUserId,
                Status       = "Open"
            };

            _db.Tasks.Add(task);
            await _db.SaveChangesAsync();

            return CreatedAtAction(nameof(GetTask), new { id = task.TaskId },
                new { task.TaskId, task.Title });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating task");
            return StatusCode(500, new { message = $"Failed to create task: {ex.Message}" });
        }
    }

    // PUT /api/tasks/5
    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateTask(int id, [FromBody] UpdateTaskRequest? req)
    {
        if (req == null)
            return BadRequest(new { message = "Request body is required." });

        try
        {
            var task = await _db.Tasks.FindAsync(id);
            if (task == null)
                return NotFound(new { message = $"Task #{id} not found." });

            void LogChange(string field, string? oldVal, string? newVal)
            {
                if (oldVal == newVal) return;
                _db.AuditLogs.Add(new AuditLog {
                    TaskId = id, ChangedById = CurrentUserId,
                    FieldName = field, OldValue = oldVal, NewValue = newVal
                });
            }

            if (req.Status      != null) { LogChange("Status",   task.Status,   req.Status);   task.Status   = req.Status; }
            if (req.Priority    != null) { LogChange("Priority", task.Priority, req.Priority); task.Priority = req.Priority; }
            if (req.Title       != null) { LogChange("Title",    task.Title,    req.Title);    task.Title    = req.Title.Trim(); }
            if (req.Description != null)   task.Description  = req.Description.Trim();
            if (req.DueDate.HasValue)      task.DueDate      = req.DueDate;
            if (req.AssignedToId.HasValue)
            {
                LogChange("AssignedTo", task.AssignedToId?.ToString(), req.AssignedToId.ToString());
                task.AssignedToId = req.AssignedToId == 0 ? null : req.AssignedToId;
            }

            task.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating task {Id}", id);
            return StatusCode(500, new { message = $"Failed to update task: {ex.Message}" });
        }
    }

    // DELETE /api/tasks/5
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteTask(int id)
    {
        try
        {
            var task = await _db.Tasks.FindAsync(id);
            if (task == null)
                return NotFound(new { message = $"Task #{id} not found." });

            _db.Tasks.Remove(task);
            await _db.SaveChangesAsync();
            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting task {Id}", id);
            return StatusCode(500, new { message = $"Failed to delete task: {ex.Message}" });
        }
    }

    // POST /api/tasks/5/comments
    [HttpPost("{id:int}/comments")]
    public async Task<IActionResult> AddComment(int id, [FromBody] AddCommentRequest? req)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.Body))
            return BadRequest(new { message = "Comment body cannot be empty." });

        try
        {
            if (!await _db.Tasks.AnyAsync(t => t.TaskId == id))
                return NotFound(new { message = $"Task #{id} not found." });

            var comment = new Comment { TaskId = id, AuthorId = CurrentUserId, Body = req.Body.Trim() };
            _db.Comments.Add(comment);
            await _db.SaveChangesAsync();
            return Ok(new { comment.CommentId, comment.CreatedAt });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding comment to task {Id}", id);
            return StatusCode(500, new { message = $"Failed to add comment: {ex.Message}" });
        }
    }
}
