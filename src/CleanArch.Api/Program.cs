using CleanArch.Api.Middleware;
using CleanArch.Application;
using CleanArch.Infrastructure;
using CleanArch.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Composition root: the one place that knows about every layer.
// Each layer registers its own services through its DependencyInjection class.
builder.Services
    .AddApplication()
    .AddPersistence(builder.Configuration.GetConnectionString("Default")
                    ?? throw new InvalidOperationException("Connection string 'Default' is missing."))
    .AddInfrastructure();

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var app = builder.Build();

app.Services.EnsurePersistenceCreated();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapControllers();

app.Run();
