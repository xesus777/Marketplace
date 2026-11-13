using MarketplaceApi.Data;
using MarketplaceApi.DTO;
using MarketplaceApi.Models;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace MarketplaceApi.Services;

public class AuthService
{
    private readonly MarketplaceDbContext _context;
    private readonly IConfiguration _config;

    public AuthService(MarketplaceDbContext context, IConfiguration config)
    {
        _context = context;
        _config = config;
    }

    public async Task<AuthResponse> RegisterAsync(UserRegisterRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Login) || string.IsNullOrWhiteSpace(request.Password))
            throw new Exception("Логин и пароль не могут быть пустыми");

        if (request.Password != request.ConfirmPassword)
            throw new Exception("Пароли не совпадают");

        if (await _context.Users.AnyAsync(u => u.Login == request.Login))
            throw new Exception("Пользователь с таким логином уже существует");

        var userRole = await _context.Roles.FirstOrDefaultAsync(r => r.Name == "User")
            ?? throw new Exception("Роль User не найдена в базе данных");

        string passwordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);

        var user = new User
        {
            Login = request.Login,
            PasswordHash = passwordHash,
            RoleId = userRole.Id
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        string token = GenerateJwtToken(user, userRole.Name);
        return new AuthResponse(token, user.Id, user.Login, userRole.Name);
    }

    public async Task<AuthResponse> LoginAsync(UserLoginRequest request)
    {
        var user = await _context.Users
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Login == request.Login);

        if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            throw new Exception("Неверный логин или пароль");

        string token = GenerateJwtToken(user, user.Role.Name);
        return new AuthResponse(token, user.Id, user.Login, user.Role.Name);
    }

    private string GenerateJwtToken(User user, string roleName)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Login),
            new Claim(ClaimTypes.Role, roleName)
        };

        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddHours(12),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
