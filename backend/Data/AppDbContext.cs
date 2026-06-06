using Microsoft.EntityFrameworkCore;
using TaskTracker.API.Models;

namespace TaskTracker.API.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User>     Users     => Set<User>();
    public DbSet<Project>  Projects  => Set<Project>();
    public DbSet<TaskItem> Tasks     => Set<TaskItem>();
    public DbSet<Comment>  Comments  => Set<Comment>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder m)
    {
        // ── Explicit primary keys ──────────────────────────────────────
        m.Entity<User>()     .HasKey(e => e.UserId);
        m.Entity<Project>()  .HasKey(e => e.ProjectId);
        m.Entity<TaskItem>() .HasKey(e => e.TaskId);
        m.Entity<Comment>()  .HasKey(e => e.CommentId);
        m.Entity<AuditLog>() .HasKey(e => e.LogId);

        // ── Map C# class names → exact SQL table names ─────────────────
        // EF Core pluralises by default (AuditLog → AuditLogs) which
        // breaks if your SQL table is named differently. Always be explicit.
        m.Entity<User>()     .ToTable("Users");
        m.Entity<Project>()  .ToTable("Projects");
        m.Entity<TaskItem>() .ToTable("Tasks");
        m.Entity<Comment>()  .ToTable("Comments");
        m.Entity<AuditLog>() .ToTable("AuditLog");   // ← SQL table is "AuditLog" not "AuditLogs"

        // ── TaskItem → AssignedTo (nullable) ───────────────────────────
        m.Entity<TaskItem>()
            .HasOne(t => t.AssignedTo)
            .WithMany(u => u.AssignedTasks)
            .HasForeignKey(t => t.AssignedToId)
            .OnDelete(DeleteBehavior.SetNull);

        // ── TaskItem → CreatedBy (required) ────────────────────────────
        m.Entity<TaskItem>()
            .HasOne(t => t.CreatedBy)
            .WithMany()
            .HasForeignKey(t => t.CreatedById)
            .OnDelete(DeleteBehavior.Restrict);

        // ── Project → Owner ────────────────────────────────────────────
        m.Entity<Project>()
            .HasOne(p => p.Owner)
            .WithMany()
            .HasForeignKey(p => p.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        // ── AuditLog → ChangedBy ───────────────────────────────────────
        m.Entity<AuditLog>()
            .HasOne(a => a.ChangedBy)
            .WithMany()
            .HasForeignKey(a => a.ChangedById)
            .OnDelete(DeleteBehavior.Restrict);

        // ── AuditLog → TaskItem ────────────────────────────────────────
        m.Entity<AuditLog>()
            .HasOne(a => a.Task)
            .WithMany(t => t.AuditLogs)
            .HasForeignKey(a => a.TaskId)
            .OnDelete(DeleteBehavior.Cascade);

        // ── Comment → Author ───────────────────────────────────────────
        m.Entity<Comment>()
            .HasOne(c => c.Author)
            .WithMany()
            .HasForeignKey(c => c.AuthorId)
            .OnDelete(DeleteBehavior.Restrict);

        // ── Comment → TaskItem ─────────────────────────────────────────
        m.Entity<Comment>()
            .HasOne(c => c.Task)
            .WithMany(t => t.Comments)
            .HasForeignKey(c => c.TaskId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
