using System.IdentityModel.Tokens.Jwt;
using System.Text;
using GestaoDespesas.Api.Services;
using GestaoDespesas.Tests.Helpers;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;

namespace GestaoDespesas.Tests;

public class TokenServiceTests
{
    private static readonly IdentityUser User = new() { Id = "user-123", Email = "ana@example.com" };

    private static TokenService CreateService() => new(TestJwtConfig.Create());

    // Decodes the token WITHOUT validating it, so we can inspect its content
    private static JwtSecurityToken Read(string token) => new JwtSecurityTokenHandler().ReadJwtToken(token);

    private static TokenValidationParameters ValidationParameters(string key) => new()
    {
        ValidateIssuer = true,
        ValidIssuer = TestJwtConfig.Issuer,
        ValidateAudience = true,
        ValidAudience = TestJwtConfig.Audience,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key))
    };

    [Fact]
    public void Token_Contains_Subject_Email_Issuer_And_Audience()
    {
        // Act
        var jwt = Read(CreateService().GenerateToken(User, new List<string>()));

        // Assert
        Assert.Equal("user-123", jwt.Subject);
        Assert.Equal("ana@example.com", jwt.Claims.First(c => c.Type == JwtRegisteredClaimNames.Email).Value);
        Assert.Equal(TestJwtConfig.Issuer, jwt.Issuer);
        Assert.Contains(TestJwtConfig.Audience, jwt.Audiences);
    }

    [Fact]
    public void Token_Contains_One_Role_Claim_Per_Role()
    {
        // Act
        var jwt = Read(CreateService().GenerateToken(User, new List<string> { "Admin", "User" }));

        // Assert
        var roles = jwt.Claims.Where(c => c.Type == "role").Select(c => c.Value).OrderBy(r => r);
        Assert.Equal(new[] { "Admin", "User" }, roles);
    }

    [Fact]
    public void Token_Without_Roles_Has_No_Role_Claim()
    {
        // Act
        var jwt = Read(CreateService().GenerateToken(User, new List<string>()));

        // Assert
        Assert.DoesNotContain(jwt.Claims, c => c.Type == "role");
    }

    [Fact]
    public void Token_Expires_After_The_Configured_Minutes()
    {
        // Arrange
        var before = DateTime.UtcNow;

        // Act
        var jwt = Read(CreateService().GenerateToken(User, new List<string>()));

        // Assert: a small tolerance, because the exp claim only has second precision
        Assert.InRange(
            jwt.ValidTo,
            before.AddMinutes(TestJwtConfig.ExpirationInMinutes - 1),
            before.AddMinutes(TestJwtConfig.ExpirationInMinutes + 1));
    }

    [Fact]
    public void Token_Is_Accepted_When_Validated_With_The_Same_Key()
    {
        // Arrange
        var token = CreateService().GenerateToken(User, new List<string>());

        // Act
        var principal = new JwtSecurityTokenHandler()
            .ValidateToken(token, ValidationParameters(TestJwtConfig.Key), out var validated);

        // Assert
        Assert.NotNull(principal);
        Assert.IsType<JwtSecurityToken>(validated);
    }

    [Fact]
    public void Token_Is_Rejected_When_Validated_With_A_Different_Key()
    {
        // Arrange: a token signed with our key...
        var token = CreateService().GenerateToken(User, new List<string>());
        var handler = new JwtSecurityTokenHandler();

        // Act + Assert: ...must fail validation with any other key (tampering protection)
        Assert.ThrowsAny<SecurityTokenException>(() =>
            handler.ValidateToken(token, ValidationParameters("another-completely-different-key-0123456789"), out _));
    }

    [Fact]
    public void Every_Token_Has_A_Unique_Id()
    {
        // Arrange
        var service = CreateService();

        // Act
        var first = Read(service.GenerateToken(User, new List<string>()));
        var second = Read(service.GenerateToken(User, new List<string>()));

        // Assert: the jti claim differs, so each token can be told apart
        Assert.NotEqual(first.Id, second.Id);
    }
}