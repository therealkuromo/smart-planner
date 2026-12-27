using SmartPlanner.API.Services;
using StackExchange.Redis;
using Microsoft.EntityFrameworkCore;
using SmartPlanner.API.Data;
using SmartPlanner.API.Seeding;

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

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Database
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection")
    ));

// CORS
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
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await DemoDataSeeder.SeedAsync(db);
}
// Swagger
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// Health Check
app.MapGet("/health", () => Results.Ok(new
{
    Status = "Healthy",
    Application = "SmartPlanner.API"
}));

// Database Health Check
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

// Redis Health Check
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