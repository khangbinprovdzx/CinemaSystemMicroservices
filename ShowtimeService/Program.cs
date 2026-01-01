using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using ShowtimeService.Data;
using ShowtimeService.Services;
using ShowtimeService.Services.Interface;
using Polly;
using Polly.Extensions.Http;
using ShowtimeService.Repositories.Interface;
using ShowtimeService.Repositories;
using ShowtimeService.Middleware; 
using ShowtimeService.BackgroundServices;
using ShowtimeService.Infrastructure.RabbitMQ;

var builder = WebApplication.CreateBuilder(args);

// ====== Database (GIỮ NGUYÊN) ======
builder.Services.AddDbContext<ShowtimeDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("SqlServerConnection")));

// ====== RabbitMQ Configuration (✅ THÊM MỚI) ======
builder.Services.Configure<RabbitMQConfiguration>(
    builder.Configuration.GetSection("RabbitMQ"));

// ====== RabbitMQ Publisher (✅ THÊM MỚI) ======
builder.Services.AddSingleton<IMessagePublisher, RabbitMQPublisher>();

// ====== Polly Policies (GIỮ NGUYÊN) ======
var retryPolicy = HttpPolicyExtensions
    .HandleTransientHttpError()
    .OrResult(msg => msg.StatusCode == System.Net.HttpStatusCode.NotFound)
    .WaitAndRetryAsync(
        retryCount: 3,
        sleepDurationProvider: retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
        onRetry: (outcome, timespan, retryCount, context) =>
        {
            var logger = context.GetLogger();
            logger?.LogWarning(
                "Retry {RetryCount} after {Delay}s due to: {Reason}",
                retryCount, timespan.TotalSeconds, outcome.Exception?.Message ?? outcome.Result?.StatusCode.ToString());
        });

var circuitBreakerPolicy = HttpPolicyExtensions
    .HandleTransientHttpError()
    .CircuitBreakerAsync(
        handledEventsAllowedBeforeBreaking: 5,
        durationOfBreak: TimeSpan.FromSeconds(30),
        onBreak: (outcome, duration) =>
        {
            Console.WriteLine($"⛔ Circuit breaker OPENED for {duration.TotalSeconds}s");
        },
        onReset: () =>
        {
            Console.WriteLine("✅ Circuit breaker RESET");
        },
        onHalfOpen: () =>
        {
            Console.WriteLine("⚡ Circuit breaker HALF-OPEN, testing...");
        });

var timeoutPolicy = Policy.TimeoutAsync<HttpResponseMessage>(TimeSpan.FromSeconds(10));

// ====== HttpClients cho External Services (GIỮ NGUYÊN) ======
builder.Services.AddHttpClient<IMovieApiClient, MovieApiClient>((serviceProvider, client) =>
{
    var config = serviceProvider.GetRequiredService<IConfiguration>();
    var baseUrl = config["ExternalServices:MovieService:BaseUrl"]!;
    var apiKey = config["ExternalServices:MovieService:ApiKey"]!;

    client.BaseAddress = new Uri(baseUrl);
    client.DefaultRequestHeaders.Add("X-API-Key", apiKey);
    client.DefaultRequestHeaders.Add("User-Agent", "ShowtimeService/1.0");
})
.AddPolicyHandler(retryPolicy)
.AddPolicyHandler(circuitBreakerPolicy)
.AddPolicyHandler(timeoutPolicy);

builder.Services.AddHttpClient<ITheaterApiClient, TheaterApiClient>((serviceProvider, client) =>
{
    var config = serviceProvider.GetRequiredService<IConfiguration>();
    var baseUrl = config["ExternalServices:TheaterService:BaseUrl"]!;
    var apiKey = config["ExternalServices:TheaterService:ApiKey"]!;

    client.BaseAddress = new Uri(baseUrl);
    client.DefaultRequestHeaders.Add("X-API-Key", apiKey);
    client.DefaultRequestHeaders.Add("User-Agent", "ShowtimeService/1.0");
})
.AddPolicyHandler(retryPolicy)
.AddPolicyHandler(circuitBreakerPolicy)
.AddPolicyHandler(timeoutPolicy);



builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// ====== Đăng ký UnitOfWork và Repositories (GIỮ NGUYÊN) ======
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IShowtimeRepository, ShowtimeRepository>();
builder.Services.AddScoped<IShowtimeSeatRepository, ShowtimeSeatRepository>();

// ====== Đăng ký Services (GIỮ NGUYÊN) ======
builder.Services.AddScoped<IShowtimeService, ShowtimeService.Services.ShowtimeService>();
builder.Services.AddScoped<IShowtimeSeatService, ShowtimeSeatService>();

// Background Service (GIỮ NGUYÊN)
builder.Services.AddHostedService<ReleaseExpiredReservationsBackgroundService>();

// ====== Controllers (GIỮ NGUYÊN) ======
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// ====== Swagger (ĐƠN GIẢN HÓA) ======
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo 
    { 
        Title = "ShowtimeService API", 
        Version = "v1",
        Description = "API quản lý suất chiếu phim (Authenticated via Gateway)"
    });

    // ❌ XÓA: Bearer authentication config
});

var app = builder.Build();

// ====== Auto migrate database (GIỮ NGUYÊN) ======
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ShowtimeDbContext>();
    db.Database.Migrate();
}

// ====== Middleware Pipeline ======
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// ✅ THAY ĐỔI: Dùng HeaderAuthenticationMiddleware
app.UseMiddleware<HeaderAuthenticationMiddleware>();

// ❌ XÓA: app.UseAuthorization();

app.MapControllers();

// ====== Startup Log (✅ CẬP NHẬT) ======
Console.WriteLine("✅ ShowtimeService started successfully");
Console.WriteLine("🔐 Authentication via Gateway headers (X-User-Id, X-User-Email, X-User-Role)");
Console.WriteLine("🔗 Service running on port 5161");
Console.WriteLine("📡 RabbitMQ Host: " + builder.Configuration["RabbitMQ:HostName"] + ":" + builder.Configuration["RabbitMQ:Port"]);
Console.WriteLine("📤 Publishing events to: cinema.exchange");

app.Run();

// ✅ Extension method cho Polly context (GIỮ NGUYÊN)
public static class PollyContextExtensions
{
    private const string LoggerKey = "ILogger";

    public static Context WithLogger(this Context context, ILogger logger)
    {
        context[LoggerKey] = logger;
        return context;
    }

    public static ILogger? GetLogger(this Context context)
    {
        if (context.TryGetValue(LoggerKey, out var logger))
        {
            return logger as ILogger;
        }
        return null;
    }
}