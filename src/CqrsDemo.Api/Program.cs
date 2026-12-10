using System.Text.Json.Serialization;
using CqrsDemo.Api.Endpoints;
using CqrsDemo.Api.Middleware;
using CqrsDemo.Application;
using CqrsDemo.Infrastructure;
using CqrsDemo.Infrastructure.Persistence;
using CqrsDemo.Infrastructure.Write;

var builder = WebApplication.CreateBuilder(args);

// The connection string lives in appsettings.json. If it is missing we fall back to a file
// next to the app, so `dotnet run` works with no setup.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Data Source=cqrs-demo.db";

// Application = MediatR + FluentValidation (commands, queries, handlers).
builder.Services.AddApplication();

// Infrastructure = the two DbContexts and the projection writer.
builder.Services.AddInfrastructure(connectionString);

// Enums as text in JSON ("InStock" instead of 2), so responses are readable.
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// First in the pipeline: every exception from here on becomes a clean HTTP response.
app.UseMiddleware<ExceptionHandlingMiddleware>();

// Swagger UI at /swagger. Kept on in every environment because this is a learning demo.
app.UseSwagger();
app.UseSwaggerUI();

app.MapGet("/", () => Results.Redirect("/swagger"));

app.MapProductEndpoints();
app.MapReportEndpoints();

// Create the database and add sample data on first run.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await DbInitializer.InitializeAsync(db);
}

app.Run();

// Needed so the test project (or anything else) can reference this assembly.
public partial class Program
{
}
