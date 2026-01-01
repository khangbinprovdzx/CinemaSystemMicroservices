using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using UserService.DTOs;
using UserService.Models;
using UserService.Repositories.Interface;
using UserService.Services.Interface;

namespace UserService.Services
{
    public class AuthService : IAuthService
    {
        private readonly IUserRepository _userRepository;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AuthService> _logger;

        public AuthService(
            IUserRepository userRepository, 
            IConfiguration configuration,
            ILogger<AuthService> logger)
        {
            _userRepository = userRepository;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<AuthResponseDto?> RegisterAsync(RegisterDto registerDto)
        {
            _logger.LogInformation("Registration attempt for email: {Email}", registerDto.Email);

            // Kiểm tra email đã tồn tại
            if (await _userRepository.EmailExistsAsync(registerDto.Email))
            {
                _logger.LogWarning("Registration failed: Email {Email} already exists", registerDto.Email);
                return null;
            }

            // Hash mật khẩu
            var passwordHash = BCrypt.Net.BCrypt.HashPassword(registerDto.Password);

            // Tạo user mới
            var user = new User
            {
                FullName = registerDto.FullName,
                Email = registerDto.Email,
                PasswordHash = passwordHash,
                PhoneNumber = registerDto.PhoneNumber,
                DateOfBirth = registerDto.DateOfBirth,
                Avatar = registerDto.Avatar, // ✨ THÊM MỚI
                RoleId = 3, // Customer
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await _userRepository.CreateUserAsync(user);
            await _userRepository.SaveChangesAsync();

            _logger.LogInformation("User registered successfully: {Email} (Customer)", registerDto.Email);

            // Lấy thông tin user kèm role
            var createdUser = await _userRepository.GetUserByEmailAsync(user.Email);
            if (createdUser == null) return null;

            // Tạo token
            var token = GenerateJwtToken(createdUser);
            var expiresAt = DateTime.UtcNow.AddHours(1);

            return new AuthResponseDto
            {
                UserId = createdUser.UserId,
                FullName = createdUser.FullName,
                Email = createdUser.Email,
                Avatar = createdUser.Avatar, // ✨ THÊM MỚI
                RoleName = createdUser.Role?.RoleName ?? "Customer",
                Token = token,
                ExpiresAt = expiresAt
            };
        }

        public async Task<AuthResponseDto?> LoginAsync(LoginDto loginDto)
        {
            _logger.LogInformation("Login attempt for email: {Email}", loginDto.Email);

            // Tìm user theo email
            var user = await _userRepository.GetUserByEmailAsync(loginDto.Email);
            if (user == null)
            {
                _logger.LogWarning("Login failed: Email {Email} not found", loginDto.Email);
                return null;
            }

            // Kiểm tra tài khoản có active không
            if (!user.IsActive)
            {
                _logger.LogWarning("Login failed: Account {Email} is inactive", loginDto.Email);
                return null;
            }

            // Verify mật khẩu
            if (!BCrypt.Net.BCrypt.Verify(loginDto.Password, user.PasswordHash))
            {
                _logger.LogWarning("Login failed: Invalid password for email {Email}", loginDto.Email);
                return null;
            }

            _logger.LogInformation("User logged in successfully: {Email} (Role: {Role})", 
                user.Email, user.Role?.RoleName);

            // Tạo token
            var token = GenerateJwtToken(user);
            var expiresAt = DateTime.UtcNow.AddHours(1);

            return new AuthResponseDto
            {
                UserId = user.UserId,
                FullName = user.FullName,
                Email = user.Email,
                Avatar = user.Avatar, // ✨ THÊM MỚI
                RoleName = user.Role?.RoleName ?? "Customer",
                Token = token,
                ExpiresAt = expiresAt
            };
        }

        public async Task<AuthResponseDto?> RegisterStaffAsync(RegisterDto registerDto)
        {
            _logger.LogInformation("Staff registration attempt for email: {Email}", registerDto.Email);

            if (await _userRepository.EmailExistsAsync(registerDto.Email))
            {
                _logger.LogWarning("Staff registration failed: Email {Email} already exists", registerDto.Email);
                return null;
            }

            var passwordHash = BCrypt.Net.BCrypt.HashPassword(registerDto.Password);

            var user = new User
            {
                FullName = registerDto.FullName,
                Email = registerDto.Email,
                PasswordHash = passwordHash,
                PhoneNumber = registerDto.PhoneNumber,
                DateOfBirth = registerDto.DateOfBirth,
                Avatar = registerDto.Avatar, // ✨ THÊM MỚI
                RoleId = 2, // Staff
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await _userRepository.CreateUserAsync(user);
            await _userRepository.SaveChangesAsync();

            _logger.LogInformation("Staff account created successfully: {Email}", registerDto.Email);

            var createdUser = await _userRepository.GetUserByEmailAsync(user.Email);
            if (createdUser == null) return null;

            var token = GenerateJwtToken(createdUser);
            var expiresAt = DateTime.UtcNow.AddHours(1);

            return new AuthResponseDto
            {
                UserId = createdUser.UserId,
                FullName = createdUser.FullName,
                Email = createdUser.Email,
                Avatar = createdUser.Avatar, // ✨ THÊM MỚI
                RoleName = createdUser.Role?.RoleName ?? "Staff",
                Token = token,
                ExpiresAt = expiresAt
            };
        }

        private string GenerateJwtToken(User user)
        {
            var jwtKey = _configuration["Jwt:Key"];
            var jwtIssuer = _configuration["Jwt:Issuer"];
            var jwtAudience = _configuration["Jwt:Audience"];

            var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey!));
            var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.UserId.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.Role, user.Role?.RoleName ?? "Customer"),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            var token = new JwtSecurityToken(
                issuer: jwtIssuer,
                audience: jwtAudience,
                claims: claims,
                expires: DateTime.UtcNow.AddHours(1),
                signingCredentials: credentials
            );

            _logger.LogDebug("JWT token generated for user {UserId} with role {Role}", 
                user.UserId, user.Role?.RoleName);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}