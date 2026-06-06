-- ============================================================
--  TASK TRACKER - Full Database Schema
--  Compatible with: MS SQL Server (SSMS)
--  Instructions: Open SSMS → New Query → Paste this → Execute
-- ============================================================

-- 1. Create the database
IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'TaskTrackerDB')
BEGIN
    CREATE DATABASE TaskTrackerDB;
END
GO

USE TaskTrackerDB;
GO

-- ============================================================
-- TABLE: Users
-- Stores all registered users (admins + developers)
-- ============================================================
IF OBJECT_ID('Users', 'U') IS NULL
CREATE TABLE Users (
    UserId      INT IDENTITY(1,1) PRIMARY KEY,  -- auto-increment ID
    FullName    NVARCHAR(100) NOT NULL,
    Email       NVARCHAR(150) NOT NULL UNIQUE,
    PasswordHash NVARCHAR(256) NOT NULL,         -- never store plain text!
    Role        NVARCHAR(50)  NOT NULL DEFAULT 'Developer',  -- Admin | Developer
    IsActive    BIT           NOT NULL DEFAULT 1,
    CreatedAt   DATETIME2     NOT NULL DEFAULT GETUTCDATE()
);
GO

-- ============================================================
-- TABLE: Projects
-- A project groups multiple tasks together
-- ============================================================
IF OBJECT_ID('Projects', 'U') IS NULL
CREATE TABLE Projects (
    ProjectId   INT IDENTITY(1,1) PRIMARY KEY,
    Name        NVARCHAR(200) NOT NULL,
    Description NVARCHAR(1000),
    OwnerId     INT NOT NULL REFERENCES Users(UserId),  -- who created it
    CreatedAt   DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    IsArchived  BIT       NOT NULL DEFAULT 0
);
GO

-- ============================================================
-- TABLE: Tasks
-- Core table — every bug/feature/task lives here
-- ============================================================
IF OBJECT_ID('Tasks', 'U') IS NULL
CREATE TABLE Tasks (
    TaskId      INT IDENTITY(1,1) PRIMARY KEY,
    ProjectId   INT           NOT NULL REFERENCES Projects(ProjectId),
    Title       NVARCHAR(300) NOT NULL,
    Description NVARCHAR(MAX),
    Status      NVARCHAR(50)  NOT NULL DEFAULT 'Open',
        -- Allowed values: Open | In Progress | In Review | Done | Closed
    Priority    NVARCHAR(50)  NOT NULL DEFAULT 'Medium',
        -- Allowed values: Low | Medium | High | Critical
    AssignedToId INT REFERENCES Users(UserId),   -- can be unassigned (NULL)
    CreatedById  INT NOT NULL REFERENCES Users(UserId),
    DueDate      DATE,
    CreatedAt    DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt    DATETIME2 NOT NULL DEFAULT GETUTCDATE()
);
GO

-- ============================================================
-- TABLE: Comments
-- Users can leave comments on any task
-- ============================================================
IF OBJECT_ID('Comments', 'U') IS NULL
CREATE TABLE Comments (
    CommentId INT IDENTITY(1,1) PRIMARY KEY,
    TaskId    INT            NOT NULL REFERENCES Tasks(TaskId) ON DELETE CASCADE,
    AuthorId  INT            NOT NULL REFERENCES Users(UserId),
    Body      NVARCHAR(2000) NOT NULL,
    CreatedAt DATETIME2      NOT NULL DEFAULT GETUTCDATE()
);
GO

-- ============================================================
-- TABLE: AuditLog
-- Records every status change for history/reporting
-- ============================================================
IF OBJECT_ID('AuditLog', 'U') IS NULL
CREATE TABLE AuditLog (
    LogId       INT IDENTITY(1,1) PRIMARY KEY,
    TaskId      INT           NOT NULL REFERENCES Tasks(TaskId),
    ChangedById INT           NOT NULL REFERENCES Users(UserId),
    FieldName   NVARCHAR(100) NOT NULL,   -- e.g. "Status", "AssignedTo"
    OldValue    NVARCHAR(500),
    NewValue    NVARCHAR(500),
    ChangedAt   DATETIME2 NOT NULL DEFAULT GETUTCDATE()
);
GO

-- ============================================================
-- SEED DATA — sample rows so the app works immediately
-- Password for ALL users below: Password123!
-- These inserts are guarded so re-running this script is safe.
-- ============================================================

IF NOT EXISTS (SELECT 1 FROM Users WHERE Email = 'admin@tasktracker.com')
    INSERT INTO Users (FullName, Email, PasswordHash, Role)
    VALUES ('Admin User', 'admin@tasktracker.com',
            '$2b$11$fmTB83sO641gUmBBiL907uIYm2vLfqfm.k94ehSUWcd9o.HXGekNS', 'Admin');
GO

IF NOT EXISTS (SELECT 1 FROM Users WHERE Email = 'ruchita@tasktracker.com')
    INSERT INTO Users (FullName, Email, PasswordHash, Role)
    VALUES ('Ruchita Patel', 'ruchita@tasktracker.com',
            '$2b$11$fmTB83sO641gUmBBiL907uIYm2vLfqfm.k94ehSUWcd9o.HXGekNS', 'Developer');
GO

IF NOT EXISTS (SELECT 1 FROM Projects WHERE Name = 'Website Redesign')
BEGIN
    INSERT INTO Projects (Name, Description, OwnerId)
    VALUES ('Website Redesign', 'Revamp the company website with React', 1),
           ('API Integration',  'Connect third-party payment API', 1);
END
GO

IF NOT EXISTS (SELECT 1 FROM Tasks WHERE Title = 'Set up React project')
BEGIN
    INSERT INTO Tasks (ProjectId, Title, Description, Status, Priority, AssignedToId, CreatedById) VALUES
    (1, 'Set up React project',  'Bootstrap with Vite',               'Done',        'High',     2, 1),
    (1, 'Build navigation bar',  'Responsive navbar with mobile menu', 'In Progress', 'Medium',   2, 1),
    (2, 'Research payment APIs', 'Compare Stripe vs PayPal',           'Open',        'High',     NULL, 1),
    (2, 'Write API wrapper',     'C# service class for HTTP calls',    'Open',        'Critical', 2, 1);
END
GO

-- USEFUL QUERIES for SSMS (copy + run any of these)
-- ============================================================

-- View all open tasks with assignee name:
-- SELECT t.TaskId, t.Title, t.Status, t.Priority, u.FullName AS AssignedTo
-- FROM Tasks t LEFT JOIN Users u ON t.AssignedToId = u.UserId
-- WHERE t.Status != 'Done' ORDER BY t.Priority;

-- Count tasks per project:
-- SELECT p.Name, COUNT(t.TaskId) AS TotalTasks
-- FROM Projects p LEFT JOIN Tasks t ON p.ProjectId = t.ProjectId
-- GROUP BY p.Name;
