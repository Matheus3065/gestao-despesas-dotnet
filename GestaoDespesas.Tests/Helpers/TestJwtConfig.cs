using Microsoft.Extensions.Configuration;

namespace GestaoDespesas.Tests.Helpers;

/// <summary>
/// Fake JWT settings used only by tests. This key protects nothing real,
/// so it is safe to keep in source control (unlike the real key in user secrets).
/// </summary>
public static class TestJwtConfig
{
    public const string Key = "unit-tests-only-secret-key-0123456789-abcdef";
    public const string Issuer = "GestaoDespesas.Tests";
    public const string Audience = "GestaoDespesas.Tests.Users";
    public const int ExpirationInMinutes = 60;

    public static IConfiguration Create() =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = Key,
                ["Jwt:Issuer"] = Issuer,
                ["Jwt:Audience"] = Audience,
                ["Jwt:ExpirationInMinutes"] = ExpirationInMinutes.ToString()
            })
            .Build();
}