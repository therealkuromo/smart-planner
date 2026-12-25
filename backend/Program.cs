
using SmartPlanner.API.Services;
using StackExchange.Redis;
using Microsoft.EntityFrameworkCore;
using SmartPlanner.API.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

builder.Services.AddScoped<PlanGeneratorService>();
builder.Services.AddScoped<PlanValidationService>();

builder.Services.AddSingleton<IConnectionMultiplexer>(sp =>
{
    var configuration = sp.GetRequiredService<IConfiguration>();
    var connectionString = configuration.GetConnectionString("Redis");

    return ConnectionMultiplexer.Connect(connectionString!);
});

builder.Services.AddOpenApi();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection")
    ));

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy
            .WithOrigins("http://localhost:5173")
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

app.MapGet("/health", () => Results.Ok(new
{
    Status = "Healthy",
    Application = "SmartPlanner.API"
}));

app.MapGet("/health/database", async (AppDbContext db) =>
{
    var connected = await db.Database.CanConnectAsync();

    return connected
        ? Results.Ok(new
        {
            Status = "Connected",
            Database = "PostgreSQL"
        })
        : Results.StatusCode(503);
});

app.MapGet("/health/redis", async (IConnectionMultiplexer redis) =>
{
    var database = redis.GetDatabase();
    var result = await database.PingAsync();

    return Results.Ok(new
    {
        Status = "Connected",
        Service = "Redis",
        ResponseTime = $"{result.TotalMilliseconds:F2} ms"
    });
});

app.UseCors("Frontend");

app.MapControllers();

app.Run();
