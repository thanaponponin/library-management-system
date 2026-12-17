using System.Net;
using System.Net.Http.Json;
using Lms.Application.Features.Auth;
using Lms.Application.Features.Users;
using Lms.Domain.Enums;

namespace Lms.IntegrationTests;

public class AuthTests(LmsApiFactory factory) : IClassFixture<LmsApiFactory>
{
    [Fact]
    public async Task Login_with_valid_credentials_returns_a_token_and_profile()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/v1/auth/login",
            new LoginRequest("librarian", "Librarian@123"), ApiClient.Json);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var auth = await response.ReadAsync<AuthResponse>();
        Assert.False(string.IsNullOrEmpty(auth.AccessToken));
        Assert.Equal(UserRole.Librarian, auth.User.Role);
    }

    [Fact]
    public async Task Login_with_a_wrong_password_returns_401()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/v1/auth/login",
            new LoginRequest("librarian", "wrong-password"), ApiClient.Json);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Registration_creates_a_member_account()
    {
        var client = await factory.AsNewMemberAsync();

        var me = await (await client.GetAsync("/api/v1/auth/me")).ReadAsync<UserDto>();
        Assert.Equal(UserRole.Member, me.Role);
    }

    [Fact]
    public async Task Registering_a_taken_username_returns_409()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/v1/auth/register",
            new RegisterRequest("librarian", "other@test.local", "Someone", "Passw0rd!"), ApiClient.Json);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/v1/books")]
    [InlineData("/api/v1/loans/me")]
    public async Task Protected_endpoints_require_a_token(string url)
    {
        var response = await factory.CreateClient().GetAsync(url);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/v1/loans")]
    [InlineData("/api/v1/users")]
    [InlineData("/api/v1/audit-logs")]
    public async Task Librarian_endpoints_are_forbidden_for_members(string url)
    {
        var member = await factory.AsNewMemberAsync();

        var response = await member.GetAsync(url);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
