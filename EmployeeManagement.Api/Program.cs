using EmployeeManagement.Api.Data;
using EmployeeManagement.Api.Models;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseInMemoryDatabase("EmployeeManagementDb"));
builder.Services.AddCors(options =>
{
    options.AddPolicy("ui", policy =>
    {
        policy.WithOrigins("http://localhost:4200")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseCors("ui");

SeedData(app);

var employeeRoutes = app.MapGroup("/api/employees");

employeeRoutes.MapGet("/", async (AppDbContext db) =>
    await db.Employees.OrderBy(e => e.Id).ToListAsync());

employeeRoutes.MapGet("/{id:int}", async (int id, AppDbContext db) =>
{
    var employee = await db.Employees.FindAsync(id);
    return employee is null ? Results.NotFound() : Results.Ok(employee);
});

employeeRoutes.MapPost("/", async (EmployeeRequest request, AppDbContext db) =>
{
    var validationError = ValidateRequest(request);
    if (validationError is not null)
    {
        return Results.BadRequest(new { message = validationError });
    }

    var employee = new Employee
    {
        FirstName = request.FirstName.Trim(),
        LastName = request.LastName.Trim(),
        Email = request.Email.Trim(),
        Department = request.Department.Trim(),
        DateOfJoining = request.DateOfJoining,
        Salary = request.Salary
    };

    db.Employees.Add(employee);
    await db.SaveChangesAsync();

    return Results.Created($"/api/employees/{employee.Id}", employee);
});

employeeRoutes.MapPut("/{id:int}", async (int id, EmployeeRequest request, AppDbContext db) =>
{
    var validationError = ValidateRequest(request);
    if (validationError is not null)
    {
        return Results.BadRequest(new { message = validationError });
    }

    var employee = await db.Employees.FindAsync(id);
    if (employee is null)
    {
        return Results.NotFound();
    }

    employee.FirstName = request.FirstName.Trim();
    employee.LastName = request.LastName.Trim();
    employee.Email = request.Email.Trim();
    employee.Department = request.Department.Trim();
    employee.DateOfJoining = request.DateOfJoining;
    employee.Salary = request.Salary;

    await db.SaveChangesAsync();
    return Results.Ok(employee);
});

employeeRoutes.MapDelete("/{id:int}", async (int id, AppDbContext db) =>
{
    var employee = await db.Employees.FindAsync(id);
    if (employee is null)
    {
        return Results.NotFound();
    }

    db.Employees.Remove(employee);
    await db.SaveChangesAsync();
    return Results.NoContent();
});

app.Run();

static string? ValidateRequest(EmployeeRequest request)
{
    if (string.IsNullOrWhiteSpace(request.FirstName) || string.IsNullOrWhiteSpace(request.LastName))
    {
        return "First name and last name are required.";
    }

    if (string.IsNullOrWhiteSpace(request.Email) || !request.Email.Contains('@'))
    {
        return "A valid email address is required.";
    }

    if (string.IsNullOrWhiteSpace(request.Department))
    {
        return "Department is required.";
    }

    if (request.Salary <= 0)
    {
        return "Salary must be greater than zero.";
    }

    return null;
}

static void SeedData(WebApplication app)
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    if (db.Employees.Any())
    {
        return;
    }

    db.Employees.AddRange(
        new Employee
        {
            FirstName = "Ava",
            LastName = "Johnson",
            Email = "ava.johnson@contoso.com",
            Department = "Engineering",
            DateOfJoining = new DateOnly(2021, 3, 15),
            Salary = 85000
        },
        new Employee
        {
            FirstName = "Noah",
            LastName = "Martinez",
            Email = "noah.martinez@contoso.com",
            Department = "Human Resources",
            DateOfJoining = new DateOnly(2020, 7, 1),
            Salary = 72000
        });

    db.SaveChanges();
}

public record EmployeeRequest(
    string FirstName,
    string LastName,
    string Email,
    string Department,
    DateOnly DateOfJoining,
    decimal Salary);
