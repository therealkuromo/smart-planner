using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;

namespace SmartPlanner.API.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IConfiguration _configuration;

    public AuthController(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public IActionResult Login([FromBody] AdminLoginRequest request)
    {
        var username = _configuration["Admin:Username"];
        var password = _configuration["Admin:Password"];
        var jwtIssuer = _configuration["Authentication:Jwt:Issuer"]!;
        var jwtAudience = _configuration["Authentication:Jwt:Audience"]!;
        var signingKey = _configuration["Authentication:Jwt:SigningKey"]!;

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            return StatusCode(503, new
            {
                Message = "اطلاعات ورود مدیر روی سرور تنظیم نشده است."
            });
        }

        if (!SecureEquals(request.Username, username) ||
            !SecureEquals(request.Password, password))
        {
            return Unauthorized(new
            {
                Message = "نام کاربری یا رمز عبور اشتباه است."
            });
        }

        var now = DateTime.UtcNow;
        var expiresAt = now.AddHours(8);
        var claims = new[]
        {
            new Claim(ClaimTypes.Name, username),
            new Claim(ClaimTypes.Role, "Admin")
        };

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: jwtIssuer,
            audience: jwtAudience,
            claims: claims,
            notBefore: now,
            expires: expiresAt,
            signingCredentials: credentials);

        return Ok(new
        {
            AccessToken = new JwtSecurityTokenHandler().WriteToken(token),
            TokenType = "Bearer",
            ExpiresAt = expiresAt,
            Username = username
        });
    }

    [HttpGet("me")]
    public IActionResult Me()
    {
        return Ok(new
        {
            IsAuthenticated = User.Identity?.IsAuthenticated == true,
            Username = User.Identity?.Name,
            Role = User.FindFirst(ClaimTypes.Role)?.Value
        });
    }

    private static bool SecureEquals(string? supplied, string expected)
    {
        var left = Encoding.UTF8.GetBytes(supplied ?? string.Empty);
        var right = Encoding.UTF8.GetBytes(expected);
        return left.Length == right.Length &&
               CryptographicOperations.FixedTimeEquals(left, right);
    }
}

public sealed class AdminLoginRequest
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}
