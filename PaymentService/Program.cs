using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using PaymentService.BackgroundServices;
using PaymentService.Data;
using PaymentService.Events.Handlers;
using PaymentService.Infrastructure.RabbitMQ;
using PaymentService.Repositories;
using PaymentService.Services;
using PaymentService.Middleware;

var builder = WebApplication.CreateBuilder(args);

// ===== Fix DateTime UTC issue với PostgreSQL =====
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

// ===== Database =====
builder.Services.AddDbContext<PaymentDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// ===== RabbitMQ Configuration =====
builder.Services.Configure<RabbitMQConfiguration>(
    builder.Configuration.GetSection("RabbitMQ"));

// ===== RabbitMQ Services =====
builder.Services.AddSingleton<IMessagePublisher, RabbitMQPublisher>();
builder.Services.AddScoped<PaymentRequestHandler>();

// ===== Repositories =====
builder.Services.AddScoped<IPaymentRepository, PaymentRepository>();
builder.Services.AddScoped<IInvoiceRepository, InvoiceRepository>();

// ===== Services =====
builder.Services.AddScoped<IPaymentService, PaymentServiceImpl>();
builder.Services.AddScoped<IInvoiceService, InvoiceServiceImpl>();

// ===== Background Services =====
builder.Services.AddHostedService<PaymentRequestConsumer>();

// ✅ HttpContextAccessor để JwtHelper có thể dùng
builder.Services.AddHttpContextAccessor();

// ===== Controllers với JSON options để fix circular reference =====
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        // ✅ Fix circular reference issue (Payment <-> Invoice)
        options.JsonSerializerOptions.ReferenceHandler = 
            System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
        
        // ✅ Ignore null values
        options.JsonSerializerOptions.DefaultIgnoreCondition = 
            System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
    });

builder.Services.AddEndpointsApiExplorer();

// ===== Swagger (Simplified - Gateway handles auth) =====
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "PaymentService API",
        Version = "v1",
        Description = "API xử lý thanh toán (Authenticated via Gateway)"
    });

    // ⚠️ Note: No JWT config here - Gateway handles authentication
    // Headers X-User-Id, X-User-Email, X-User-Role will be injected by Gateway
});

// ===== CORS =====
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// ===== Auto migrate database =====
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PaymentDbContext>();
    db.Database.Migrate();
}

// ===== Middleware Pipeline =====
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AllowAll");

// ✅ Header Authentication Middleware (reads X-User-* headers from Gateway)
app.UseMiddleware<HeaderAuthenticationMiddleware>();

app.MapControllers();

// ===== Startup Log =====
var logger = app.Services.GetRequiredService<ILogger<Program>>();
logger.LogInformation("🚀 PaymentService started with RabbitMQ integration");
logger.LogInformation("🔐 Authentication via Gateway headers (X-User-Id, X-User-Email, X-User-Role)");
logger.LogInformation("🔗 Service running on port 5079");
logger.LogInformation("📡 RabbitMQ Host: {Host}:{Port}",
    builder.Configuration["RabbitMQ:HostName"],
    builder.Configuration["RabbitMQ:Port"]);

app.Run();