using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using Serilog;
using TheaterService.Data;
using TheaterService.Repositories;
using TheaterService.Repositories.Interface;
using TheaterService.Services;
using TheaterService.Services.Interface;
using TheaterService.Middleware; // ✅ THAY ĐỔI: Import middleware mới

// ====== Cấu hình Serilog (GIỮ NGUYÊN) ======
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Service", "TheaterService")
    .WriteTo.Console()
    .CreateLogger();

try
{
    Log.Information("🚀 Starting TheaterService application...");

    var builder = WebApplication.CreateBuilder(args);
    builder.Host.UseSerilog();

    // ====== Database (GIỮ NGUYÊN) ======
    builder.Services.AddDbContext<TheaterDbContext>(options =>
        options.UseNpgsql(builder.Configuration.GetConnectionString("PostgresConnection")));

    // ====== Đăng ký DI (GIỮ NGUYÊN) ======
    builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
    builder.Services.AddScoped<ISeatTypeService, SeatTypeService>();
    builder.Services.AddScoped<ICinemaService, CinemaService>();
    builder.Services.AddScoped<IRoomService, RoomService>();
    builder.Services.AddScoped<ISeatTemplateService, SeatTemplateService>();


    builder.Services.AddControllers();
    builder.Services.AddEndpointsApiExplorer();

    // ====== Swagger (ĐƠN GIẢN HÓA) ======
    builder.Services.AddSwaggerGen(c =>
    {
        c.SwaggerDoc("v1", new OpenApiInfo 
        { 
            Title = "TheaterService API", 
            Version = "v1",
            Description = "Cinema Theater Management API (Authenticated via Gateway)"
        });

        // ❌ XÓA: Bearer authentication config (Gateway xử lý rồi)
    });

    var app = builder.Build();

    // ====== Auto migrate (GIỮ NGUYÊN) ======
    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<TheaterDbContext>();
        db.Database.Migrate();
    }

    // ====== Middleware pipeline ======
    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

    // ✅ THAY ĐỔI: Dùng HeaderAuthenticationMiddleware
    app.UseMiddleware<HeaderAuthenticationMiddleware>();

    // ❌ XÓA: app.UseAuthorization();

    app.MapControllers();

    Log.Information("✅ TheaterService started successfully");
    Log.Information("📍 Authentication via Gateway headers (X-User-Id, X-User-Email, X-User-Role)");
    Log.Information("🔗 Service running on port 5253");

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}