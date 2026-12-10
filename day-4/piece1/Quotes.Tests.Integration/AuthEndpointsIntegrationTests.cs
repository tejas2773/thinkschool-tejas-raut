using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Quotes.Tests.Integration;

[Collection(SqlServerCollection.Name)]
public sealed class AuthEndpointsIntegrationTests(SqlServerFixture sqlServer)
{
    [Fact]
    public async Task Login_ValidSeededUser_ReturnsAccessAndRefreshTokens()
    {
        using var factory = new QuotesApiFactory(sqlServer);
        using var client = factory.CreateClient();

        using var response = await LoginAsync(client, factory.TestUserPassword);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());
        Assert.False(string.IsNullOrWhiteSpace(
            document.RootElement.GetProperty("access_token").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(
            document.RootElement.GetProperty("refresh_token").GetString()));
    }

    [Fact]
    public async Task Login_InvalidCredentials_ReturnsUnauthorized()
    {
        using var factory = new QuotesApiFactory(sqlServer);
        using var client = factory.CreateClient();

        using var response = await LoginAsync(client, "wrong-password");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Refresh_ValidToken_RotatesRefreshToken()
    {
        using var factory = new QuotesApiFactory(sqlServer);
        using var client = factory.CreateClient();
        var originalToken = await LoginAndGetRefreshTokenAsync(
            client, factory.TestUserPassword);

        using var response = await client.PostAsJsonAsync(
            "/api/auth/refresh",
            new { refreshToken = originalToken });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());
        var replacement = document.RootElement
            .GetProperty("refresh_token")
            .GetString();
        Assert.False(string.IsNullOrWhiteSpace(replacement));
        Assert.NotEqual(originalToken, replacement);
    }

    [Fact]
    public async Task Refresh_InvalidToken_ReturnsUnauthorized()
    {
        using var factory = new QuotesApiFactory(sqlServer);
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/auth/refresh",
            new { refreshToken = "not-a-refresh-token" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Logout_ValidToken_RevokesRefreshToken()
    {
        using var factory = new QuotesApiFactory(sqlServer);
        using var client = factory.CreateClient();
        var refreshToken = await LoginAndGetRefreshTokenAsync(
            client, factory.TestUserPassword);

        using var logout = await client.PostAsJsonAsync(
            "/api/auth/logout",
            new { refreshToken });
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        using var refresh = await client.PostAsJsonAsync(
            "/api/auth/refresh",
            new { refreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
    }

    [Fact]
    public async Task Logout_InvalidToken_ReturnsBadRequest()
    {
        using var factory = new QuotesApiFactory(sqlServer);
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/auth/logout",
            new { refreshToken = "not-a-refresh-token" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static Task<HttpResponseMessage> LoginAsync(
        HttpClient client,
        string password)
    {
        return client.PostAsJsonAsync(
            "/api/auth/login",
            new { email = "test@quotes.local", password });
    }

    private static async Task<string> LoginAndGetRefreshTokenAsync(
        HttpClient client,
        string password)
    {
        using var login = await LoginAsync(client, password);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        using var document = JsonDocument.Parse(
            await login.Content.ReadAsStringAsync());
        return document.RootElement
            .GetProperty("refresh_token")
            .GetString()
            ?? throw new InvalidOperationException(
                "Login response did not contain a refresh token.");
    }
}
