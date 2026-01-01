using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using Serilog;
using MovieService.Data;
using MovieService.Repositories;
using MovieService.Repositories.Interfaces;
using MovieService.Services;
using MovieService.Services.Interfaces;
using MovieService.Middleware; 

// ====== Cấu hình Serilog (GIỮ NGUYÊN) ======
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", Serilog.Events.LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore", Serilog.Events.LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Service", "MovieService")
    .WriteTo.Console(
        outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}")
    .WriteTo.File(
        path: "logs/movieservice-.log",
        rollingInterval: RollingInterval.Day,
        outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}",
        retainedFileCountLimit: 30)
    .CreateLogger();

try
{
    Log.Information("🚀 Starting MovieService application...");

    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog();

    // ====== Cấu hình Database (GIỮ NGUYÊN) ======
    builder.Services.AddDbContext<MovieDbContext>(options =>
        options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

    // ====== Đăng ký UnitOfWork và Repositories (GIỮ NGUYÊN) ======
    builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
    builder.Services.AddScoped<IMovieRepository, MovieRepository>();
    builder.Services.AddScoped<IGenreRepository, GenreRepository>();
    builder.Services.AddScoped<IPersonRepository, PersonRepository>();
    builder.Services.AddScoped<IReviewRepository, ReviewRepository>();
    builder.Services.AddScoped<IMovieImageRepository, MovieImageRepository>();
    builder.Services.AddScoped<IFavoriteRepository, FavoriteRepository>();
    builder.Services.AddScoped<IMovieGenreRepository, MovieGenreRepository>();
    builder.Services.AddScoped<IMoviePersonRepository, MoviePersonRepository>();

    // ====== Đăng ký RabbitMQ Services (GIỮ NGUYÊN) ======
    builder.Services.AddSingleton<RabbitMQService>();
    builder.Services.AddScoped<IUserServiceClient, UserServiceClient>();

    // ====== Đăng ký Services (GIỮ NGUYÊN) ======
    builder.Services.AddScoped<IGenreService, GenreService>();
    builder.Services.AddScoped<IPersonService, PersonService>();
    builder.Services.AddScoped<IMovieService, MovieService.Services.MovieService>();
    builder.Services.AddScoped<IReviewService, ReviewService>();
    builder.Services.AddScoped<IFavoriteService, FavoriteService>();
    builder.Services.AddScoped<IStatisticsService, StatisticsService>();
    builder.Services.AddScoped<IMovieGenreService, MovieGenreService>();
    builder.Services.AddScoped<IMoviePersonService, MoviePersonService>();
    builder.Services.AddScoped<IMovieImageService, MovieImageService>();


    builder.Services.AddCors(options =>
    {
        options.AddPolicy("AllowAll", policy =>
        {
            policy.AllowAnyOrigin()
                  .AllowAnyMethod()
                  .AllowAnyHeader();
        });
    });

    builder.Services.AddControllers();
    builder.Services.AddEndpointsApiExplorer();

    // ====== Cấu hình Swagger (ĐƠN GIẢN HÓA) ======
    builder.Services.AddSwaggerGen(c =>
    {
        c.SwaggerDoc("v1", new OpenApiInfo
        {
            Title = "MovieService API",
            Version = "v1",
            Description = "Cinema Movie Management API (Authenticated via Gateway)"
        });

        // ❌ XÓA: Bearer authentication config (Gateway xử lý rồi)
    });

    var app = builder.Build();

    // ====== Database Migration (GIỮ NGUYÊN) ======
    var isEfCommand = args.Any(arg => arg.Contains("migrations") || arg.Contains("database"));
    
    if (!isEfCommand)
    {
        using (var scope = app.Services.CreateScope())
        {
            var services = scope.ServiceProvider;
            var context = services.GetRequiredService<MovieDbContext>();
            await context.Database.MigrateAsync();
        }
    }

    // ====== Middleware Pipeline ======
    app.UseSerilogRequestLogging();

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI(c =>
        {
            c.SwaggerEndpoint("/swagger/v1/swagger.json", "MovieService API v1");
        });
    }

    // ✅ THAY ĐỔI: Dùng HeaderAuthenticationMiddleware thay vì JwtValidationMiddleware
    app.UseMiddleware<HeaderAuthenticationMiddleware>();

    app.UseCors("AllowAll");
    
    // ❌ XÓA: app.UseAuthorization();
    
    app.MapControllers();

    if (!isEfCommand)
    {
        Log.Information("✅ MovieService started successfully");
        Log.Information("📍 Authentication via Gateway headers (X-User-Id, X-User-Email, X-User-Role)");
        Log.Information("🔗 Service running on port 5134");
        app.Run();
    }
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}



// {
//   "name": "Tom Cruise",
//   "bio": "Tom Cruise là diễn viên, nhà sản xuất phim người Mỹ, nổi tiếng với các vai diễn trong Top Gun, Mission: Impossible, và Jerry Maguire.",
//   "photoUrl": "https://upload.wikimedia.org/wikipedia/commons/8/8f/Tom_Cruise_by_Gage_Skidmore_2019.jpg",
//   "dateOfBirth": "1962-07-03",
//   "nationality": "Mỹ"
// }



// {
//   "name": "Tom Cruise Number 2",
//   "bio": "Tom Cruise là diễn viên, nhà sản xuất phim người Mỹ, nổi tiếng với các vai diễn trong Top Gun, Mission: Impossible, và Jerry Maguire.",
//   "photoUrl": "https://upload.wikimedia.org/wikipedia/commons/8/8f/Tom_Cruise_by_Gage_Skidmore_2019.jpg",
//   "dateOfBirth": "1962-07-03",
//   "nationality": "Mỹ"
// }



// {
//   "success": true,
//   "message": "Movie updated successfully",
//   "data": {
//     "movieId": 1,
//     "title": "Hiệp Si Bóng Đêm",
//     "description": "Batman battles the Joker in this epic superhero film",
//     "duration": 152,
//     "language": "English",
//     "releaseDate": "2008-07-18T00:00:00Z",
//     "status": "NowShowing",
//     "posterUrl": "https://image.tmdb.org/t/p/original/qJ2tW6WMUDux911r6m7haRef0WH.jpg",
//     "trailerUrl": "https://www.youtube.com/watch?v=EXeTwQWrcwY",
//     "rating": "PG-13",
//     "country": "USA",
//     "averageRating": 0,
//     "totalReviews": 0,
//     "viewCount": 0,
//     "genres": [
//       {
//         "genreId": 1,
//         "name": "Action & Adventure",
//         "description": "Action and adventure movies",
//         "movieCount": 0
//       }
//     ],
//     "cast": [],
//     "directors": [],
//     "producers": [],
//     "images": [],
//     "topReviews": []
//   },
//   "errors": []
// }
