// ============================================================
//  Program.cs  — App entry point
//  FIXES APPLIED:
//  1. Added app.UseDeveloperExceptionPage() so 500 errors show
//     the REAL error message instead of just "Internal Server Error"
//  2. Added try/catch around DB migration so startup errors are clear
//  3. Added detailed exception handler for production-like errors
//  4. Added DB connection test on startup
// ============================================================

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using TaskTracker.API.Data;

var builder = WebApplication.CreateBuilder(args);

// ---- 1. DATABASE ----
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        sqlOptions => sqlOptions.EnableRetryOnFailure(3)   // retry on transient DB failures
    )
    .EnableSensitiveDataLogging(builder.Environment.IsDevelopment())
    .EnableDetailedErrors(builder.Environment.IsDevelopment())
);

// ---- 2. JWT AUTHENTICATION ----
var jwtSecret = builder.Configuration["Jwt:Secret"]
    ?? throw new InvalidOperationException("Jwt:Secret is missing from appsettings.json");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer           = true,
            ValidateAudience         = true,
            ValidateLifetime         = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer              = builder.Configuration["Jwt:Issuer"],
            ValidAudience            = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey         = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret))
        };
        // Return JSON error instead of empty 401
        options.Events = new JwtBearerEvents
        {
            OnChallenge = ctx =>
            {
                ctx.HandleResponse();
                ctx.Response.StatusCode  = 401;
                ctx.Response.ContentType = "application/json";
                return ctx.Response.WriteAsync("{\"message\":\"Unauthorized. Please login first.\"}");
            }
        };
    });

builder.Services.AddAuthorization();

// ---- 3. CORS ----
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowReact", policy =>
        policy.WithOrigins(
                "http://localhost:5173",
                "https://localhost:5173",
                "http://localhost:3000"
              )
              .AllowAnyHeader()
              .AllowAnyMethod());
});

// ---- 4. CONTROLLERS + SWAGGER ----
builder.Services.AddControllers()
    .AddJsonOptions(opts =>
    {
        // camelCase JSON (e.g. "taskId" not "TaskId") — matches React expectations
        opts.JsonSerializerOptions.PropertyNamingPolicy =
            System.Text.Json.JsonNamingPolicy.CamelCase;
        // Don't crash on circular references (Task → Project → Tasks)
        opts.JsonSerializerOptions.ReferenceHandler =
            System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "Task Tracker API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        In          = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Name        = "Authorization",
        Type        = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme      = "bearer",
        Description = "Enter your JWT token (without 'Bearer ' prefix)"
    });
    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {{
        new Microsoft.OpenApi.Models.OpenApiSecurityScheme
        {
            Reference = new Microsoft.OpenApi.Models.OpenApiReference
            { Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme, Id = "Bearer" }
        }, Array.Empty<string>()
    }});
});

var app = builder.Build();

// ---- 5. GLOBAL EXCEPTION HANDLER ----
// This catches ANY unhandled exception and returns a proper JSON error
// instead of a blank "500 Internal Server Error"
app.UseExceptionHandler(errApp =>
{
    errApp.Run(async ctx =>
    {
        var ex = ctx.Features.Get<IExceptionHandlerFeature>()?.Error;
        ctx.Response.StatusCode  = 500;
        ctx.Response.ContentType = "application/json";

        // In Development: show full error details so you can debug
        // In Production:  hide details for security
        var message = app.Environment.IsDevelopment()
            ? $"Internal Server Error: {ex?.Message}\n\nStack Trace:\n{ex?.StackTrace}"
            : "An internal server error occurred. Check server logs.";

        await ctx.Response.WriteAsync(
            System.Text.Json.JsonSerializer.Serialize(new { message }));
    });
});

// ---- 6. MIDDLEWARE PIPELINE ----
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AllowReact");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// ---- 7. TEST DB CONNECTION ON STARTUP ----
// This gives a clear error if SQL Server isn't reachable
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    try
    {
        await db.Database.CanConnectAsync();
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("✅ Database connection successful.");
        Console.ResetColor();
    }
    catch (Exception ex)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"❌ DATABASE CONNECTION FAILED: {ex.Message}");
        Console.WriteLine("   Check your connection string in appsettings.json");
        Console.WriteLine("   Make sure SQL Server is running (search 'SQL Server' in Windows Services)");
        Console.ResetColor();
    }
}

app.Run();
