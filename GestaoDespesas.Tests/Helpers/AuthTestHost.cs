using GestaoDespesas.Api.Controllers;
using GestaoDespesas.Api.Data;
using GestaoDespesas.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GestaoDespesas.Tests.Helpers;

/// <summary>
/// Wires a real ASP.NET Core Identity (UserManager, RoleManager) on top of the
/// in-memory SQLite database, plus a ready-to-use AuthController.
/// Same default password rules as production, because AddIdentity uses the defaults too.
/// </summary>
public sealed class AuthTestHost : IDisposable
{
    private readonly TestDb _db = new();
    private readonly ServiceProvider _provider;

    public UserManager<IdentityUser> UserManager { get; }
    public RoleManager<IdentityRole> RoleManager { get; }
    public AuthController Controller { get; }

    public AuthTestHost()
    {
        IConfiguration configuration = TestJwtConfig.Create();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<ApplicationDbContext>(_db.Context);
        services.AddIdentityCore<IdentityUser>()
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>();

        _provider = services.BuildServiceProvider();

        UserManager = _provider.GetRequiredService<UserManager<IdentityUser>>();
        RoleManager = _provider.GetRequiredService<RoleManager<IdentityRole>>();
        Controller = new AuthController(UserManager, new TokenService(configuration), configuration);
    }

    public void Dispose()
    {
        _provider.Dispose();
        _db.Dispose();
    }
}
