# Task Tracker — Full Stack Project
### C# ASP.NET Core Web API + React + MS SQL Server

---

## Project Structure (What Each File Does)

```
tasktracker/
├── database/
│   └── schema.sql              ← Run this in SSMS first
│
├── backend/
│   ├── TaskTracker.API.csproj  ← NuGet packages list
│   ├── appsettings.json        ← DB connection string + JWT config
│   ├── Program.cs              ← App startup (registers all services)
│   ├── Data/
│   │   └── AppDbContext.cs     ← EF Core: C# ↔ SQL Server bridge
│   ├── Models/
│   │   └── Entities.cs        ← C# classes = DB tables + DTOs
│   └── Controllers/
│       ├── AuthController.cs   ← POST /api/auth/login
│       ├── TasksController.cs  ← Full CRUD for tasks
│       └── ProjectsController.cs ← Projects API
│
└── frontend/
    ├── package.json            ← npm packages list
    ├── vite.config.js          ← Dev server config
    ├── tailwind.config.js      ← CSS framework config
    └── src/
        ├── main.jsx            ← React entry point
        ├── App.jsx             ← Routing (which URL → which page)
        ├── index.css           ← Global styles
        ├── context/
        │   └── AuthContext.jsx ← Global login state
        ├── services/
        │   └── api.js          ← All HTTP calls to the backend
        └── pages/
            ├── LoginPage.jsx       ← /login
            ├── DashboardPage.jsx   ← /dashboard (task list)
            ├── TaskDetailPage.jsx  ← /tasks/:id
            └── CreateTaskPage.jsx  ← /tasks/new
```

---

## Step-by-Step Setup Guide

> **You are new to this** — follow these steps exactly in order. Don't skip ahead!

---

### STEP 1 — Install the Prerequisites

You need these tools installed on your computer. If you already have one, skip it.

**A) SQL Server (free Developer edition)**
- Download from: https://www.microsoft.com/en-us/sql-server/sql-server-downloads
- Choose "Developer" edition → install with default settings

**B) SQL Server Management Studio (SSMS)**
- Download from: https://aka.ms/ssmsfullsetup
- This is the visual tool to see your database

**C) .NET 8 SDK**
- Download from: https://dotnet.microsoft.com/download
- After installing, open a terminal and verify: `dotnet --version`
- You should see: `8.0.xxx`

**D) Node.js (for React)**
- Download from: https://nodejs.org (choose LTS version)
- After installing, verify: `node --version` → should show `v20.x.x`

**E) Visual Studio Code (code editor)**
- Download from: https://code.visualstudio.com
- Install the extension: **C# Dev Kit** (from Microsoft)

---

### STEP 2 — Set Up the Database

1. Open **SQL Server Management Studio (SSMS)**
2. Connect to: `localhost` with **Windows Authentication**
3. Click the **New Query** button (top toolbar)
4. Open the file `database/schema.sql` in any text editor
5. Copy ALL the content and paste it into SSMS
6. Click **Execute** (or press F5)
7. You should see: `Commands completed successfully`
8. In the left panel (Object Explorer), expand:
   `localhost → Databases → TaskTrackerDB → Tables`
   You should see 5 tables: Users, Projects, Tasks, Comments, AuditLog 

---

### STEP 3 — Run the Backend (C# API)

1. Open a **terminal** (PowerShell or Command Prompt)
2. Navigate to the backend folder:
   ```
   cd path/to/tasktracker/backend
   ```
3. Install NuGet packages (like npm install but for C#):
   ```
   dotnet restore
   ```
4. Start the server:
   ```
   dotnet run
   ```
5. You should see:
   ```
   Now listening on: http://localhost:5000
   ```
6. Open your browser: **http://localhost:5000/swagger**
   You'll see the Swagger UI — an interactive page where you can test all API endpoints! 

> **What just happened?** .NET read your code, compiled it, connected to SQL Server, and started a web server on port 5000. Every HTTP request to `/api/...` now goes to your controllers.

---

### STEP 4 — Test the Login API in Swagger

Before touching the frontend, verify the backend works:

1. In Swagger at http://localhost:5000/swagger
2. Find **POST /api/auth/login** → click it → click **Try it out**
3. Paste this into the request body:
   ```json
   {
     "email": "admin@tasktracker.com",
     "password": "Password123!"
   }
   ```
4. Click **Execute**
5. You should get a 200 response with a token like:
   ```json
   { "token": "eyJhbGciOiJ...", "fullName": "Admin User", "role": "Admin" }
   ```
   Backend is working!

> **If you get 401 Unauthorized** — the seed data passwords in schema.sql are placeholder hashes. In a real setup you'd run a seed script. For now, use the Register endpoint to create a fresh user with a real BCrypt hash.

---

### STEP 5 — Run the Frontend (React)

1. Open a **NEW terminal window** (keep the backend running!)
2. Navigate to the frontend folder:
   ```
   cd path/to/tasktracker/frontend
   ```
3. Install npm packages:
   ```
   npm install
   ```
4. Start the React dev server:
   ```
   npm run dev
   ```
5. You should see:
   ```
   VITE v5.x.x ready
   Local: http://localhost:5173/
   ```
6. Open: **http://localhost:5173** 

---

### STEP 6 — Create a Real User (One-Time Setup)

Since the seed data has placeholder password hashes, register a real user:

1. In Swagger: **POST /api/auth/register**
2. Body:
   ```json
   {
     "fullName": "Admin User",
     "email": "admin@tasktracker.com",
     "password": "Password123!"
   }
   ```
3. Now log in with those credentials in the React app at http://localhost:5173

---

## How the Pieces Talk to Each Other

```
Browser (React)                Backend (C# API)              Database (SQL Server)
     │                               │                               │
     │  POST /api/auth/login         │                               │
     │──────────────────────────────►│                               │
     │                               │  SELECT * FROM Users          │
     │                               │  WHERE Email = ...            │
     │                               │──────────────────────────────►│
     │                               │◄──────────────────────────────│
     │                               │  BCrypt.Verify(password)      │
     │◄──────────────────────────────│                               │
     │  { token: "eyJ..." }          │                               │
     │                               │                               │
     │  GET /api/tasks               │                               │
     │  Authorization: Bearer eyJ... │                               │
     │──────────────────────────────►│                               │
     │                               │  SELECT t.*, u.FullName...    │
     │                               │──────────────────────────────►│
     │◄──────────────────────────────│◄──────────────────────────────│
     │  [{ taskId:1, title:... }]    │                               │
```

---

## Key Concepts Explained Simply

### What is a REST API?
It's a set of URLs your frontend calls to read/write data:
- `GET /api/tasks` → "give me all tasks" (read)
- `POST /api/tasks` → "create a new task" (write)
- `PUT /api/tasks/5` → "update task #5" (write)
- `DELETE /api/tasks/5` → "delete task #5" (write)

### What is JWT?
JSON Web Token. After login, the server gives you a signed "pass". You show this pass on every future request instead of entering your password again. It expires after 8 hours.

### What is Entity Framework Core?
Instead of writing raw SQL like `SELECT * FROM Tasks`, you write C# like:
```csharp
var tasks = await _db.Tasks.Where(t => t.Status == "Open").ToListAsync();
```
EF Core translates this to SQL for you automatically.

### What is React Context?
A way to share data (like "who is logged in") with all components without passing props everywhere. Think of it like a global variable that any component can read.

---

## Common Errors & Fixes

| Error | Fix |
|---|---|
| `Cannot open database "TaskTrackerDB"` | Run schema.sql in SSMS first (Step 2) |
| `dotnet: command not found` | Install .NET 8 SDK (Step 1C) |
| `401 Unauthorized` on all API calls | Token expired or wrong — log in again |
| `CORS error` in browser console | Make sure backend is running on port 5000 |
| `npm: command not found` | Install Node.js (Step 1D) |
| React page is blank | Open browser console (F12) and check for errors |

---

## What to Build Next (Learning Path)

1. **Add user assignment dropdown** in CreateTaskPage
2. **Add a Projects page** listing all projects with their task counts
3. **Add search** — filter tasks by title keyword
4. **Add due date warnings** — highlight overdue tasks in red
5. **Add email notifications** — send email when a task is assigned
6. **Write unit tests** using xUnit (C#) and Vitest (React)
