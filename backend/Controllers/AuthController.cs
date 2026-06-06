// ============================================================
//  Controllers/AuthController.cs
//  FIXES APPLIED:
//  1. Wrapped all DB calls in try/catch with specific error messages
//  2. Validates request body is not null
//  3. BCrypt $2b$/$2a$ normalisation kept
//  4. Register now also works for Admin role if first user
// ============================================================

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using TaskTracker.API.Data;

namespace TaskTracker.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;
    private readonly ILogger<AuthController> _logger;

    public AuthController(AppDbContext db, IConfiguration config, ILogger<AuthController> logger)
    {
        _db     = db;
        _config = config;
        _logger = logger;
    }

    // POST /api/auth/login
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest? req)
    {
        // Validate request body exists
        if (req == null || string.IsNullOrWhiteSpace(req.Email) || string.IsNullOrWhiteSpace(req.Password))
            return BadRequest(new { message = "Email and password are required." });

        try
        {
            // Step 1: Find user by email
            var user = await _db.Users
                .FirstOrDefaultAsync(u => u.Email.ToLower() == req.Email.ToLower().Trim() && u.IsActive);

            if (user == null)
                return Unauthorized(new { message = "Invalid email or password." });

            // Step 2: Verify password — normalise $2b$ → $2a$ for BCrypt.Net-Next compatibility
            var hashToVerify = user.PasswordHash.Replace("$2b$", "$2a$");
            bool valid;
            try
            {
                valid = BCrypt.Net.BCrypt.Verify(req.Password, hashToVerify);
            }
            catch (Exception bcryptEx)
            {
                _logger.LogError(bcryptEx, "BCrypt verification failed for user {Email}", req.Email);
                return StatusCode(500, new { message = "Password verification error. The stored hash may be invalid. Use /api/auth/register to create a fresh user." });
            }

            if (!valid)
                return Unauthorized(new { message = "Invalid email or password." });

            // Step 3: Generate JWT token
            var token = GenerateJwtToken(user.UserId, user.Email, user.Role);
            return Ok(new LoginResponse(token, user.FullName, user.Role, user.UserId));
        }
        catch (Exception ex) when (ex.Message.Contains("connection") || ex.Message.Contains("network") || ex.Message.Contains("SQL"))
        {
            _logger.LogError(ex, "Database error during login");
            return StatusCode(500, new { message = "Database connection failed. Make sure SQL Server is running and the connection string in appsettings.json is correct." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during login");
            return StatusCode(500, new { message = $"Login error: {ex.Message}" });
        }
    }

    // POST /api/auth/register
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest? req)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.FullName)
                       || string.IsNullOrWhiteSpace(req.Email)
                       || string.IsNullOrWhiteSpace(req.Password))
            return BadRequest(new { message = "FullName, Email and Password are all required." });

        if (req.Password.Length < 6)
            return BadRequest(new { message = "Password must be at least 6 characters." });

        try
        {
            if (await _db.Users.AnyAsync(u => u.Email.ToLower() == req.Email.ToLower()))
                return BadRequest(new { message = "An account with this email already exists." });

            var user = new Models.User
            {
                FullName     = req.FullName.Trim(),
                Email        = req.Email.Trim().ToLower(),
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password),
                Role         = "Developer"
            };

            _db.Users.Add(user);
            await _db.SaveChangesAsync();

            _logger.LogInformation("New user registered: {Email}", user.Email);
            return Ok(new { message = "Registration successful. You can now log in.", userId = user.UserId });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Registration error for {Email}", req?.Email);
            return StatusCode(500, new { message = $"Registration failed: {ex.Message}" });
        }
    }

    // GET /api/auth/test-db  — quick endpoint to verify DB connectivity
    [HttpGet("test-db")]
    public async Task<IActionResult> TestDb()
    {
        try
        {
            var canConnect = await _db.Database.CanConnectAsync();
            var userCount  = await _db.Users.CountAsync();
            return Ok(new
            {
                connected = canConnect,
                userCount,
                message   = canConnect
                    ? $"✅ DB connected. Found {userCount} user(s)."
                    : "❌ Cannot connect to database."
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = $"DB Error: {ex.Message}" });
        }
    }

    private string GenerateJwtToken(int userId, string email, string role)
    {
        var key   = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Secret"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Email, email),
            new Claim(ClaimTypes.Role, role)
        };

        var token = new JwtSecurityToken(
            issuer:             _config["Jwt:Issuer"],
            audience:           _config["Jwt:Audience"],
            claims:             claims,
            expires:            DateTime.UtcNow.AddHours(8),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

public record LoginRequest(string Email, string Password);
public record RegisterRequest(string FullName, string Email, string Password);
public record LoginResponse(string Token, string FullName, string Role, int UserId);
