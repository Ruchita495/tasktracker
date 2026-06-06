// ============================================================
//  Models/Entities.cs
//  NOTE: The task model is called "TaskItem" (not "Task") to
//  avoid conflict with System.Threading.Tasks.Task in .NET.
//  The SQL table is still named "Tasks" (set in AppDbContext).
// ============================================================

namespace TaskTracker.API.Models
{

// ---------- USER ----------
public class User
{
    public int    UserId       { get; set; }
    public string FullName     { get; set; } = string.Empty;
    public string Email        { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role         { get; set; } = "Developer";
    public bool   IsActive     { get; set; } = true;
    public DateTime CreatedAt  { get; set; } = DateTime.UtcNow;

    public ICollection<TaskItem> AssignedTasks { get; set; } = new List<TaskItem>();
}

// ---------- PROJECT ----------
public class Project
{
    public int     ProjectId   { get; set; }
    public string  Name        { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int     OwnerId     { get; set; }
    public User    Owner       { get; set; } = null!;
    public DateTime CreatedAt  { get; set; } = DateTime.UtcNow;
    public bool    IsArchived  { get; set; } = false;

    public ICollection<TaskItem> Tasks { get; set; } = new List<TaskItem>();
}

// ---------- TASK ITEM ----------
// Class name is TaskItem to avoid conflict with System.Threading.Tasks.Task
// The actual SQL table name is "Tasks" (configured in AppDbContext)
public class TaskItem
{
    public int     TaskId      { get; set; }
    public int     ProjectId   { get; set; }
    public Project Project     { get; set; } = null!;

    public string  Title       { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string  Status      { get; set; } = "Open";
    public string  Priority    { get; set; } = "Medium";

    public int?    AssignedToId { get; set; }
    public User?   AssignedTo   { get; set; }

    public int     CreatedById  { get; set; }
    public User    CreatedBy    { get; set; } = null!;

    public DateTime? DueDate    { get; set; }
    public DateTime  CreatedAt  { get; set; } = DateTime.UtcNow;
    public DateTime  UpdatedAt  { get; set; } = DateTime.UtcNow;

    public ICollection<Comment>  Comments  { get; set; } = new List<Comment>();
    public ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();
}

// ---------- COMMENT ----------
public class Comment
{
    public int      CommentId { get; set; }
    public int      TaskId    { get; set; }
    public TaskItem Task      { get; set; } = null!;
    public int      AuthorId  { get; set; }
    public User     Author    { get; set; } = null!;
    public string   Body      { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

// ---------- AUDIT LOG ----------
public class AuditLog
{
    public int      LogId       { get; set; }
    public int      TaskId      { get; set; }
    public TaskItem Task        { get; set; } = null!;
    public int      ChangedById { get; set; }
    public User     ChangedBy   { get; set; } = null!;
    public string   FieldName   { get; set; } = string.Empty;
    public string?  OldValue    { get; set; }
    public string?  NewValue    { get; set; }
    public DateTime ChangedAt   { get; set; } = DateTime.UtcNow;
}

}

// ============================================================
//  DTOs — what the API sends/receives (not the raw DB models)
// ============================================================

namespace TaskTracker.API.DTOs
{
public record LoginRequest(string Email, string Password);
public record LoginResponse(string Token, string FullName, string Role, int UserId);

public record TaskDto(
    int       TaskId,
    string    Title,
    string    Status,
    string    Priority,
    string?   AssignedToName,
    string    ProjectName,
    DateTime? DueDate,
    DateTime  UpdatedAt
);

public record CreateTaskRequest(
    int       ProjectId,
    string    Title,
    string?   Description,
    string?   Priority,
    int?      AssignedToId,
    DateTime? DueDate
);

public record UpdateTaskRequest(
    string?   Title,
    string?   Description,
    string?   Status,
    string?   Priority,
    int?      AssignedToId,
    DateTime? DueDate
);

public record AddCommentRequest(string Body);
public record CommentDto(int CommentId, string AuthorName, string Body, DateTime CreatedAt);
public record ProjectDto(int ProjectId, string Name, string? Description, int TaskCount);
}
