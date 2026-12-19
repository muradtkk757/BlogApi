using System.Text.Json;
using System.Text.Json.Serialization;
using BlogApi.Data;
using BlogApi.Filters;
using BlogApi.Middleware;
using BlogApi.Services;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers(options =>
    {
        options.Filters.Add<FluentValidationFilter>();
    })
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddValidatorsFromAssemblyContaining<Program>();

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Info.Title = "Relational Blog API";
        document.Info.Version = "v1";
        document.Info.Description =
            "REST API modeling Users -> Posts -> Comments and many-to-many Tags with PostgreSQL, FluentValidation, and RFC 7807 ProblemDetails error handling.";
        return Task.CompletedTask;
    });
});

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IPostService, PostService>();
builder.Services.AddScoped<ICommentService, CommentService>();
builder.Services.AddScoped<ITagService, TagService>();

var app = builder.Build();

var autoMigrate = string.Equals(
    builder.Configuration["AUTO_MIGRATE"] ?? builder.Configuration["AutoMigrate"],
    "true",
    StringComparison.OrdinalIgnoreCase);

if (autoMigrate)
{
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (dbContext.Database.IsRelational())
    {
        await dbContext.Database.MigrateAsync();
    }
}

var seedData = string.Equals(
    builder.Configuration["SEED_DATA"] ?? builder.Configuration["SeedData"],
    "true",
    StringComparison.OrdinalIgnoreCase)
    || app.Environment.IsDevelopment();

if (seedData && !app.Environment.IsEnvironment("Testing"))
{
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await DbSeeder.SeedAsync(dbContext);
}

app.UseMiddleware<GlobalExceptionMiddleware>();

app.MapOpenApi();

app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi/v1.json", "Relational Blog API v1");
    options.RoutePrefix = "swagger";
});

app.MapScalarApiReference(options =>
{
    options.Title = "Relational Blog API";
});

app.MapGet("/health", async (AppDbContext dbContext, CancellationToken cancellationToken) =>
{
    bool canConnect;
    try
    {
        canConnect = await dbContext.Database.CanConnectAsync(cancellationToken);
    }
    catch
    {
        canConnect = false;
    }

    if (!canConnect)
    {
        return Results.Json(
            new { status = "Unhealthy", database = "Disconnected", timestamp = DateTime.UtcNow },
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }

    return Results.Ok(new { status = "Healthy", database = "Connected", timestamp = DateTime.UtcNow });
})
.WithName("HealthCheck")
.WithTags("Health")
.Produces(StatusCodes.Status200OK)
.Produces(StatusCodes.Status503ServiceUnavailable);

app.MapControllers();

await app.RunAsync();

public partial class Program { }
