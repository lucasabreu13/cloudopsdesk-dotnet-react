namespace CloudOpsDesk.Api.Auth;

public sealed class JwtOptions
{
    public string Issuer { get; init; } = "CloudOpsDesk";
    public string Audience { get; init; } = "CloudOpsDesk.Web";
    public string SigningKey { get; init; } = "CloudOpsDesk-demo-signing-key-2026-change-me";
    public int TokenMinutes { get; init; } = 120;
    public string DemoUsername { get; init; } = "lucas.demo";
    public string DemoPassword { get; init; } = "CloudOpsDesk!2026";
    public string DefaultRole { get; init; } = "Admin";
    public string DefaultTenantSlug { get; init; } = "retail-cloud";
}
