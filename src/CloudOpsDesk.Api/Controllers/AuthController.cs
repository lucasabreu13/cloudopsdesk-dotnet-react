using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using CloudOpsDesk.Api.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace CloudOpsDesk.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/auth")]
public sealed class AuthController(IOptions<JwtOptions> options) : ControllerBase
{
    private static readonly HashSet<string> AllowedRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        "Admin",
        "Agent",
        "Viewer"
    };

    private readonly JwtOptions _options = options.Value;

    [HttpPost("token")]
    public ActionResult<AuthTokenResponse> CreateToken(AuthTokenRequest request)
    {
        if (!IsValidDemoCredential(request))
        {
            return Unauthorized(new { title = "Invalid credentials." });
        }

        var role = NormalizeRole(request.Role);
        var tenantSlug = string.IsNullOrWhiteSpace(request.TenantSlug)
            ? _options.DefaultTenantSlug
            : request.TenantSlug.Trim().ToLowerInvariant();
        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(Math.Clamp(_options.TokenMinutes, 15, 480));
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims:
            [
                new Claim(JwtRegisteredClaimNames.Sub, request.Username.Trim()),
                new Claim(ClaimTypes.Name, request.Username.Trim()),
                new Claim(ClaimTypes.Role, role),
                new Claim("tenant_slug", tenantSlug)
            ],
            expires: expiresAt.UtcDateTime,
            signingCredentials: credentials);

        return Ok(new AuthTokenResponse(
            new JwtSecurityTokenHandler().WriteToken(token),
            "Bearer",
            expiresAt,
            role,
            tenantSlug));
    }

    private bool IsValidDemoCredential(AuthTokenRequest request)
    {
        return string.Equals(request.Username, _options.DemoUsername, StringComparison.Ordinal)
            && string.Equals(request.Password, _options.DemoPassword, StringComparison.Ordinal);
    }

    private string NormalizeRole(string? role)
    {
        var requestedRole = string.IsNullOrWhiteSpace(role) ? _options.DefaultRole : role.Trim();

        return AllowedRoles.Contains(requestedRole) ? requestedRole : _options.DefaultRole;
    }
}
