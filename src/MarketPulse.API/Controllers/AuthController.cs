using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using MarketPulse.Core.Options;
using MarketPulse.Core.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace MarketPulse.API.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly AuthenticationOptions _authOptions;
    private readonly IWebHostEnvironment _environment;

    public AuthController(IOptions<MarketPulseOptions> options, IWebHostEnvironment environment)
    {
        _authOptions = options.Value.Authentication;
        _environment = environment;
    }

    /// <summary>
    /// Issues a development JWT for role-based authorization testing. Disabled in production.
    /// </summary>
    [HttpPost("dev-token")]
    [AllowAnonymous]
    public IActionResult CreateDevelopmentToken([FromBody] DevelopmentTokenRequest request)
    {
        if (!_environment.IsDevelopment() || !_authOptions.EnableDevelopmentTokenEndpoint)
        {
            return NotFound();
        }

        var role = request.Role?.Trim();
        if (role is not (
            MarketPulseRoles.Administrator or
            MarketPulseRoles.Analyst or
            MarketPulseRoles.Viewer))
        {
            return BadRequest(new { error = "Role must be Administrator, Analyst, or Viewer." });
        }

        var expires = DateTime.UtcNow.AddHours(8);
        var token = CreateToken(request.Username ?? "dev-user", role, expires);
        return Ok(new
        {
            accessToken = token,
            tokenType = "Bearer",
            expiresAtUtc = expires,
            role
        });
    }

    [HttpGet("me")]
    [Authorize(Policy = MarketPulsePolicies.ViewerOrAbove)]
    public IActionResult Me()
    {
        return Ok(new
        {
            name = User.Identity?.Name,
            roles = User.FindAll(ClaimTypes.Role).Select(claim => claim.Value).ToArray()
        });
    }

    private string CreateToken(string username, string role, DateTime expiresUtc)
    {
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, username),
            new Claim(JwtRegisteredClaimNames.UniqueName, username),
            new Claim(ClaimTypes.Role, role)
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_authOptions.JwtSigningKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: _authOptions.JwtIssuer,
            audience: _authOptions.JwtAudience,
            claims: claims,
            expires: expiresUtc,
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public sealed class DevelopmentTokenRequest
    {
        public string? Username { get; set; }

        public string? Role { get; set; }
    }
}