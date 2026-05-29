namespace CloudOpsDesk.Api.Auth;

public sealed record AuthTokenResponse(
    string AccessToken,
    string TokenType,
    DateTimeOffset ExpiresAt,
    string Role,
    string TenantSlug);
