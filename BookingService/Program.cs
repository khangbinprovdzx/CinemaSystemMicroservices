using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using BookingService.Data;
using BookingService.Repositories;
using BookingService.Repositories.Interface;
using BookingService.Services;
using BookingService.Services.Interface;
using BookingService.Middleware; 
using BookingService.BackgroundServices;
using BookingService.Infrastructure.RabbitMQ;
using BookingService.Events.Handlers;
using Polly;
using Polly.Extensions.Http;
using System;
using Microsoft.Extensions.DependencyInjection;
using System.Net.Http;

var builder = WebApplication.CreateBuilder(args);

// FIX DateTime UTC issue với PostgreSQL (GIỮ NGUYÊN)
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

// ====== Database (GIỮ NGUYÊN) ======
builder.Services.AddDbContext<BookingDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("PostgresConnection")));

// ====== Unit of Work Pattern (GIỮ NGUYÊN) ======
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

// ====== RabbitMQ Configuration (GIỮ NGUYÊN) ======
builder.Services.Configure<RabbitMQConfiguration>(
    builder.Configuration.GetSection("RabbitMQ"));

// ====== RabbitMQ Services (GIỮ NGUYÊN) ======
builder.Services.AddSingleton<IMessagePublisher, RabbitMQPublisher>();
builder.Services.AddScoped<PaymentEventHandler>();
builder.Services.AddScoped<SeatsReleasedEventHandler>();  // ✅ THÊM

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
                retryCount, timespan.TotalSeconds,
                outcome.Exception?.Message ?? outcome.Result?.StatusCode.ToString());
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

var timeoutPolicy = Policy.TimeoutAsync<HttpResponseMessage>(TimeSpan.FromSeconds(30));

// ====== HttpClient cho ShowtimeService (GIỮ NGUYÊN) ======
builder.Services.AddHttpClient<IShowtimeApiClient, ShowtimeApiClient>((serviceProvider, client) =>
{
    var config = serviceProvider.GetRequiredService<IConfiguration>();
    var baseUrl = config["ExternalServices:ShowtimeService:BaseUrl"]!;
    var apiKey = config["ExternalServices:ShowtimeService:ApiKey"]!;

    client.BaseAddress = new Uri(baseUrl);
    client.DefaultRequestHeaders.Add("X-Api-Key", apiKey);
    client.DefaultRequestHeaders.Add("User-Agent", "BookingService/1.0");
})
.AddPolicyHandler(retryPolicy)
.AddPolicyHandler(circuitBreakerPolicy)
.AddPolicyHandler(timeoutPolicy);


// ====== Đăng ký Services (GIỮ NGUYÊN) ======
builder.Services.AddScoped<IQRCodeService, QRCodeService>();
builder.Services.AddScoped<ITicketService, TicketService>();
builder.Services.AddScoped<IPaymentHistoryService, PaymentHistoryService>();
builder.Services.AddScoped<IBookingDetailService, BookingDetailService>();
builder.Services.AddScoped<IBookingService, BookingServiceImpl>();

// ====== Background Services (GIỮ NGUYÊN) ======
builder.Services.AddHostedService<ExpireBookingsBackgroundService>();
builder.Services.AddHostedService<PaymentResponseConsumer>();
builder.Services.AddHostedService<SeatsReleasedConsumer>(); 

// HttpContextAccessor để JwtHelper có thể dùng (GIỮ NGUYÊN)
builder.Services.AddHttpContextAccessor();

// ❌ XÓA: AddAuthorization
// builder.Services.AddAuthorization();

// ====== CORS (GIỮ NGUYÊN) ======
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// ====== Controllers (GIỮ NGUYÊN) ======
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// ====== Swagger (ĐƠN GIẢN HÓA) ======
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "BookingService API",
        Version = "v1",
        Description = "API quản lý đặt vé xem phim (Authenticated via Gateway)"
    });

    c.SwaggerDoc("internal", new OpenApiInfo
    {
        Title = "BookingService Internal API",
        Version = "v1",
        Description = "API cho inter-service communication (API Key required)"
    });

    // ✅ GIỮ: API Key cho Internal Services
    c.AddSecurityDefinition("ApiKey", new OpenApiSecurityScheme
    {
        Name = "X-Api-Key",
        Type = SecuritySchemeType.ApiKey,
        In = ParameterLocation.Header,
        Description = "API Key cho Internal Services"
    });

    // ❌ XÓA: JWT Bearer config (Gateway xử lý rồi)
});

var app = builder.Build();

// ====== Auto migrate database (GIỮ NGUYÊN) ======
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<BookingDbContext>();
    db.Database.Migrate();
}

// ====== Middleware Pipeline ======
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Public API");
        c.SwaggerEndpoint("/swagger/internal/swagger.json", "Internal API");
    });
}

app.UseCors("AllowAll");

// ✅ THAY ĐỔI: Dùng HeaderAuthenticationMiddleware
app.UseMiddleware<HeaderAuthenticationMiddleware>();

// ❌ XÓA: app.UseAuthorization();

app.MapControllers();

// ====== Startup Log (GIỮ NGUYÊN) ======
var logger = app.Services.GetRequiredService<ILogger<Program>>();
logger.LogInformation("🚀 BookingService started with RabbitMQ integration");
logger.LogInformation("🔐 Authentication via Gateway headers (X-User-Id, X-User-Email, X-User-Role)");
logger.LogInformation("🔗 Service running on port 5106");
logger.LogInformation("📡 RabbitMQ Host: {Host}:{Port}",
    builder.Configuration["RabbitMQ:HostName"],
    builder.Configuration["RabbitMQ:Port"]);
logger.LogInformation("📥 Subscribed to: payment.confirmed, payment.failed, payment.refunded, seats.released");  // ✅ THÊM

app.Run();

// ====== Polly Extension (GIỮ NGUYÊN) ======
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