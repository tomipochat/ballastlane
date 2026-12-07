namespace FeatureFlags.Api;

/// <summary>
/// The service exposes two APIs, each with its own OpenAPI document:
/// the Flags API (CRUD + evaluation) and the Identity API (register, login, current user).
/// </summary>
public static class ApiGroups
{
    public const string Flags = "flags";
    public const string Identity = "identity";
}
