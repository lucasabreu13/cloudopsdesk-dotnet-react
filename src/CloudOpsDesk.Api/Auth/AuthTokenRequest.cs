namespace CloudOpsDesk.Api.Auth;

public sealed record AuthTokenRequest(
    string Username,
    string Password,
    string? Role = null,
    string? TenantSlug = null);
