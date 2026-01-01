using Ocelot.DependencyInjection;
using Ocelot.Middleware;
using GatewayAPI.Middleware;


var builder = WebApplication.CreateBuilder(args);

// ✅ Add Ocelot configuration
builder.Configuration.AddJsonFile("ocelot.json", optional: false, reloadOnChange: true);

// ✅ Add JWT Configuration (từ UserService)
builder.Configuration.AddInMemoryCollection(new Dictionary<string, string>
{
    ["Jwt:Key"] = "KhangSuperSecretKeyThatIsAtLeast32CharactersLong!",
    ["Jwt:Issuer"] = "UserService",
    ["Jwt:Audience"] = "CinemaSystem"
}!);

// ✅ Add Ocelot
builder.Services.AddMemoryCache();

builder.Services.AddOcelot();


// ✅ Add CORS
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

// ✅ CRITICAL: Thứ tự middleware rất quan trọng!
app.UseCors("AllowAll");

// ✅ JWT Authentication Middleware (trước Ocelot)
app.UseMiddleware<JwtAuthenticationMiddleware>();

// ✅ Use Ocelot middleware
await app.UseOcelot();

Console.WriteLine("🚀 Gateway is running on http://localhost:5000");
Console.WriteLine("✅ JWT Authentication enabled");
Console.WriteLine("📍 Public endpoints:");
Console.WriteLine("   - POST /api/auth/register");
Console.WriteLine("   - POST /api/auth/login");
Console.WriteLine("   - GET /api/movies/**");
Console.WriteLine("   - GET /api/genres/**");
Console.WriteLine("   - GET /api/persons/**");
Console.WriteLine("   - GET /api/cinemas/**");
Console.WriteLine("   - GET /api/rooms/**");
Console.WriteLine("   - GET /api/seat-types/**");
Console.WriteLine("   - GET /api/showtimes/**");
Console.WriteLine("🔒 Protected endpoints require Bearer token");

app.Run();