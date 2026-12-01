namespace SIMS.Web.Areas.Identity.Pages.Account;

/// <summary>
/// Holds static configuration flags resolved at startup so Razor Pages can read them
/// without going through the configuration provider.
/// </summary>
public static class ExternalLoginConfig
{
    public static bool GoogleEnabled { get; private set; }
    public static bool FacebookEnabled { get; private set; }
    public static bool GitHubEnabled { get; private set; }
    public static bool MicrosoftEnabled { get; private set; }

    public static bool IsEnabled => GoogleEnabled || FacebookEnabled || GitHubEnabled || MicrosoftEnabled;

    public static string DefaultRole { get; private set; } = "Student";

    public static IReadOnlyDictionary<string, string> RoleRules { get; private set; } =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    public static void Configure(IConfiguration configuration)
    {
        GoogleEnabled = !string.IsNullOrWhiteSpace(configuration["Authentication:Google:ClientId"])
                        && !string.IsNullOrWhiteSpace(configuration["Authentication:Google:ClientSecret"]);

        FacebookEnabled = !string.IsNullOrWhiteSpace(configuration["Authentication:Facebook:AppId"])
                          && !string.IsNullOrWhiteSpace(configuration["Authentication:Facebook:AppSecret"]);

        GitHubEnabled = !string.IsNullOrWhiteSpace(configuration["Authentication:GitHub:ClientId"])
                        && !string.IsNullOrWhiteSpace(configuration["Authentication:GitHub:ClientSecret"]);

        MicrosoftEnabled = !string.IsNullOrWhiteSpace(configuration["Authentication:Microsoft:ClientId"])
                           && !string.IsNullOrWhiteSpace(configuration["Authentication:Microsoft:ClientSecret"]);

        DefaultRole = configuration["Authentication:Google:DefaultRole"] ?? "Student";

        var rules = configuration.GetSection("Authentication:Google:RoleRules").Get<Dictionary<string, string>>();
        RoleRules = rules is null
            ? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, string>(rules, StringComparer.OrdinalIgnoreCase);
    }

    public static bool IsProviderEnabled(string? provider) => provider?.ToLowerInvariant() switch
    {
        "google" => GoogleEnabled,
        "facebook" => FacebookEnabled,
        "github" => GitHubEnabled,
        "microsoft" => MicrosoftEnabled,
        _ => false
    };

    public static string ResolveRole(string email)
    {
        if (string.IsNullOrWhiteSpace(email)) return DefaultRole;
        return RoleRules.TryGetValue(email, out var role) && !string.IsNullOrWhiteSpace(role)
            ? role
            : DefaultRole;
    }
}
