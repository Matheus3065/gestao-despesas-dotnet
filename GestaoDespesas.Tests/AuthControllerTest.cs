using System.IdentityModel.Tokens.Jwt;
using GestaoDespesas.Api.DTOs;
using GestaoDespesas.Tests.Helpers;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace GestaoDespesas.Tests;

public class AuthControllerTests
{
    private const string Email = "ana@example.com";
    private const string Password = "Passw0rd!";   // meets the default Identity password rules

    // Creates a user directly through Identity (skips the controller)
    private static async Task<IdentityUser> CreateUserAsync(AuthTestHost host)
    {
        var user = new IdentityUser { UserName = Email, Email = Email };
        var result = await host.UserManager.CreateAsync(user, Password);
        Assert.True(result.Succeeded);
        return user;
    }

    // Blocks a user the same way the admin endpoint does: lockout until the end of time
    private static async Task BlockAsync(AuthTestHost host, IdentityUser user)
    {
        await host.UserManager.SetLockoutEnabledAsync(user, true);
        await host.UserManager.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);
    }

    private static Task<ActionResult<AuthResponseDto>> LoginAsync(AuthTestHost host, string email, string password) =>
        host.Controller.Login(new LoginDto { Email = email, Password = password });

    [Fact]
    public async Task Register_Creates_User_With_Hashed_Password()
    {
        // Arrange
        using var host = new AuthTestHost();

        // Act
        var result = await host.Controller.Register(new RegisterDto { Email = Email, Password = Password });

        // Assert: the user exists and the password is stored hashed, never in plain text
        Assert.IsType<OkObjectResult>(result);
        var user = await host.UserManager.FindByEmailAsync(Email);
        Assert.NotNull(user);
        Assert.NotNull(user.PasswordHash);
        Assert.NotEqual(Password, user.PasswordHash);
    }

    [Fact]
    public async Task Register_Duplicate_Email_Returns_BadRequest()
    {
        // Arrange
        using var host = new AuthTestHost();
        await CreateUserAsync(host);

        // Act
        var result = await host.Controller.Register(new RegisterDto { Email = Email, Password = Password });

        // Assert
        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task Register_Weak_Password_Returns_BadRequest()
    {
        // Arrange
        using var host = new AuthTestHost();

        // Act: too short, no digit, no uppercase, no symbol
        var result = await host.Controller.Register(new RegisterDto { Email = Email, Password = "abc" });

        // Assert
        Assert.IsType<BadRequestObjectResult>(result);
        Assert.Null(await host.UserManager.FindByEmailAsync(Email));
    }

    [Fact]
    public async Task Login_With_Correct_Credentials_Returns_A_Token_For_That_User()
    {
        // Arrange
        using var host = new AuthTestHost();
        var user = await CreateUserAsync(host);

        // Act
        var result = await LoginAsync(host, Email, Password);

        // Assert
        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var body = Assert.IsType<AuthResponseDto>(ok.Value);
        Assert.False(string.IsNullOrWhiteSpace(body.Token));
        Assert.Equal(user.Id, new JwtSecurityTokenHandler().ReadJwtToken(body.Token).Subject);
    }

    [Fact]
    public async Task Login_With_Wrong_Password_Returns_Unauthorized()
    {
        // Arrange
        using var host = new AuthTestHost();
        await CreateUserAsync(host);

        // Act
        var result = await LoginAsync(host, Email, "Wr0ng-password!");

        // Assert
        Assert.IsType<UnauthorizedObjectResult>(result.Result);
    }

    [Fact]
    public async Task Login_Unknown_Email_Gives_Same_Response_As_Wrong_Password()
    {
        // Arrange
        using var host = new AuthTestHost();
        await CreateUserAsync(host);

        // Act
        var wrongPassword = await LoginAsync(host, Email, "Wr0ng-password!");
        var unknownEmail = await LoginAsync(host, "nobody@example.com", Password);

        // Assert: identical message, so an attacker cannot tell which emails exist
        var first = Assert.IsType<UnauthorizedObjectResult>(wrongPassword.Result);
        var second = Assert.IsType<UnauthorizedObjectResult>(unknownEmail.Result);
        Assert.Equal(first.Value, second.Value);
    }

    [Fact]
    public async Task Login_Blocked_User_Returns_403()
    {
        // Arrange
        using var host = new AuthTestHost();
        var user = await CreateUserAsync(host);
        await BlockAsync(host, user);

        // Act: correct password, but the account is blocked
        var result = await LoginAsync(host, Email, Password);

        // Assert: 403 and no token
        var response = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(403, response.StatusCode);
    }

    [Fact]
    public async Task Login_Blocked_User_With_Wrong_Password_Returns_401()
    {
        // Arrange
        using var host = new AuthTestHost();
        var user = await CreateUserAsync(host);
        await BlockAsync(host, user);

        // Act: wrong password on a blocked account
        var result = await LoginAsync(host, Email, "Wr0ng-password!");

        // Assert: still a plain 401, so the blocked state is not leaked to someone who
        // does not know the password
        Assert.IsType<UnauthorizedObjectResult>(result.Result);
    }

    [Fact]
    public async Task Login_Works_Again_After_The_User_Is_Unblocked()
    {
        // Arrange
        using var host = new AuthTestHost();
        var user = await CreateUserAsync(host);
        await BlockAsync(host, user);
        await host.UserManager.SetLockoutEndDateAsync(user, null);

        // Act
        var result = await LoginAsync(host, Email, Password);

        // Assert
        Assert.IsType<OkObjectResult>(result.Result);
    }

    [Fact]
    public async Task Login_Admin_User_Gets_The_Role_Claim_In_The_Token()
    {
        // Arrange: a user that belongs to the Admin role
        using var host = new AuthTestHost();
        var user = await CreateUserAsync(host);
        await host.RoleManager.CreateAsync(new IdentityRole("Admin"));
        await host.UserManager.AddToRoleAsync(user, "Admin");

        // Act
        var result = await LoginAsync(host, Email, Password);

        // Assert
        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var body = Assert.IsType<AuthResponseDto>(ok.Value);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(body.Token);
        Assert.Contains(jwt.Claims, c => c.Type == "role" && c.Value == "Admin");
    }
}