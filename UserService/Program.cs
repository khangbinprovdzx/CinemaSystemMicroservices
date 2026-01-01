using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;
using System.Security.Claims;
using Serilog;
using UserService.Data;
using UserService.Models;
using UserService.Repositories;
using UserService.Repositories.Interface;
using UserService.Services;
using UserService.Services.Interface;
using UserService.Middleware;

// ====== Cấu hình Serilog ======
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", Serilog.Events.LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore", Serilog.Events.LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Service", "UserService")
    .WriteTo.Console(
        outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}")
    .WriteTo.File(
        path: "logs/userservice-.log",
        rollingInterval: RollingInterval.Day,
        outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}",
        retainedFileCountLimit: 30)
    .CreateLogger();

try
{
    Log.Information("🚀 Starting UserService application...");

    var builder = WebApplication.CreateBuilder(args);

    // Sử dụng Serilog
    builder.Host.UseSerilog();

    // ====== Cấu hình Database ======
    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

    // ====== Đăng ký Repository và Service ======
    builder.Services.AddScoped<IUserRepository, UserRepository>();
    builder.Services.AddScoped<IAuthService, AuthService>();
    builder.Services.AddScoped<IUserService, UserService.Services.UserService>();
    builder.Services.AddHostedService<UserInfoConsumer>();

    // ====== Cấu hình JWT ======
    var jwtKey = builder.Configuration["Jwt:Key"];
    var jwtIssuer = builder.Configuration["Jwt:Issuer"];
    var jwtAudience = builder.Configuration["Jwt:Audience"];

    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.SaveToken = true;
        options.RequireHttpsMetadata = false;
        
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey!)),
            ClockSkew = TimeSpan.FromMinutes(5),
            NameClaimType = ClaimTypes.Name,
            RoleClaimType = ClaimTypes.Role
        };

        options.Events = new JwtBearerEvents
        {
            OnAuthenticationFailed = context =>
            {
                Log.Warning("Authentication failed: {Error}", context.Exception.Message);
                return Task.CompletedTask;
            },
            OnTokenValidated = context =>
            {
                var email = context.Principal?.FindFirst(ClaimTypes.Email)?.Value;
                var role = context.Principal?.FindFirst(ClaimTypes.Role)?.Value;
                Log.Information("Token validated for user {Email} with role {Role}", email, role);
                return Task.CompletedTask;
            }
        };
    });

    builder.Services.AddAuthorization();

    // ====== Cấu hình CORS ======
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

    // ====== Cấu hình Swagger với JWT ======
    builder.Services.AddSwaggerGen(c =>
    {
        c.SwaggerDoc("v1", new OpenApiInfo 
        { 
            Title = "UserService API", 
            Version = "v1",
            Description = "Cinema User Management API with JWT Authentication"
        });

        c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "Bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "JWT Authorization header. Enter your token in the text input below."
        });

        c.AddSecurityRequirement(new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference
                    {
                        Type = ReferenceType.SecurityScheme,
                        Id = "Bearer"
                    }
                },
                Array.Empty<string>()
            }
        });
    });

    var app = builder.Build();

    // ====== Seed Admin và Roles ======
    using (var scope = app.Services.CreateScope())
    {
        var services = scope.ServiceProvider;
        var context = services.GetRequiredService<AppDbContext>();

        try
        {
            Log.Information("Checking database and running migrations...");
            await context.Database.MigrateAsync();
            Log.Information("Database migration completed successfully");

            // Seed Roles
            var roles = new[] 
            { 
                new { Id = 1, Name = "Admin" },
                new { Id = 2, Name = "Staff" },
                new { Id = 3, Name = "Customer" }
            };

            foreach (var roleData in roles)
            {
                var role = await context.Roles.FirstOrDefaultAsync(r => r.RoleId == roleData.Id);
                if (role == null)
                {
                    context.Roles.Add(new Role { RoleId = roleData.Id, RoleName = roleData.Name });
                    await context.SaveChangesAsync();
                    Log.Information("Role {RoleName} created with ID {RoleId}", roleData.Name, roleData.Id);
                }
            }

            // Seed Admin User
            var adminEmail = "admin@example.com";
            var adminExists = await context.Users.AnyAsync(u => u.Email == adminEmail);
            
            if (!adminExists)
            {
                var passwordHash = BCrypt.Net.BCrypt.HashPassword("Admin123");
                var adminUser = new User
                {
                    FullName = "Admin User",
                    Email = adminEmail,
                    PasswordHash = passwordHash,
                    RoleId = 1,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                context.Users.Add(adminUser);
                await context.SaveChangesAsync();
                
                Log.Information("Admin account created successfully - Email: {Email}", adminEmail);
            }
            else
            {
                Log.Information("Admin account already exists");
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error occurred during database setup");
            throw;
        }
    }

    // ====== Middleware Pipeline ======
    
    // Serilog Request Logging (log mọi HTTP request)
    app.UseSerilogRequestLogging(options =>
    {
        options.MessageTemplate = "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms";
        options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
        {
            diagnosticContext.Set("RequestHost", httpContext.Request.Host.Value);
            diagnosticContext.Set("UserAgent", httpContext.Request.Headers["User-Agent"].ToString());
        };
    });

    // Global Exception Handler
    app.UseMiddleware<GlobalExceptionHandler>();

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI(c =>
        {
            c.SwaggerEndpoint("/swagger/v1/swagger.json", "UserService API v1");
        });
    }

    app.UseCors("AllowAll");

    app.UseAuthentication();
    app.UseAuthorization();

    app.MapControllers();

    Log.Information("UserService started successfully on {Environment}", app.Environment.EnvironmentName);
    Log.Information("Swagger UI available at: http://localhost:5166/swagger");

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


// {
//   "email": "Khang123@gmail.com",
//   "password": "Khang123"
// }

// {
//   "fullName": "Super Staff",
//   "email": "Staff123@gmail.com",
//   "password": "Staff123",
//   "phoneNumber": "0111111111",
//   "dateOfBirth": "2000-12-25T03:46:15.613Z"
// }



