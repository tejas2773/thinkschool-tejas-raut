using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using QuotesApi.Services;

namespace QuotesApi.Tests;

public class QuoteAuthorizationTests
{
    [Fact]
    public async Task CreateQuote_WithoutSubject_ReturnsForbidden()
    {
        await WithApiAsync(async (client, signingKey, _, _, _) =>
        {
            SetBearerToken(client, signingKey, subject: null);

            using var response = await client.PostAsJsonAsync(
                "/api/quotes", new { author = "Test author", text = "Test quote" });

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        });
    }

    [Fact]
    public async Task DeleteQuote_AsDifferentUser_ReturnsForbidden()
    {
        await WithApiAsync(async (client, signingKey, _, _, _) =>
        {
            SetBearerToken(client, signingKey, subject: "1");

            using var created = await client.PostAsJsonAsync(
                "/api/quotes", new { author = "Test author", text = "Owned quote" });

            Assert.Equal(HttpStatusCode.OK, created.StatusCode);

            using var quote = JsonDocument.Parse(
                await created.Content.ReadAsStringAsync());

            var quoteId = quote.RootElement.GetProperty("id").GetInt32();

            SetBearerToken(client, signingKey, subject: "2");

            using var forbidden = await client.DeleteAsync($"/api/quotes/{quoteId}");

            Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

            SetBearerToken(client, signingKey, subject: "1");

            using var deleted = await client.DeleteAsync($"/api/quotes/{quoteId}");

            Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        });
    }

    [Fact]
    public async Task AnonymousWriteRequests_ReturnUnauthorized()
    {
        await WithApiAsync(async (client, _, _, _, _) =>
        {
            using var createQuote = await client.PostAsJsonAsync(
                "/api/quotes", new { author = "Test author", text = "Test quote" });
            Assert.Equal(HttpStatusCode.Unauthorized, createQuote.StatusCode);

            using var deleteQuote = await client.DeleteAsync("/api/quotes/1");
            Assert.Equal(HttpStatusCode.Unauthorized, deleteQuote.StatusCode);

            using var createCollection = await client.PostAsJsonAsync(
                "/collections/", new { name = "My Quotes", ownerId = 1 });
            Assert.Equal(HttpStatusCode.Unauthorized, createCollection.StatusCode);

            using var addQuote = await client.PostAsync(
                "/collections/1/items/1", content: null);
            Assert.Equal(HttpStatusCode.Unauthorized, addQuote.StatusCode);

            using var removeQuote = await client.DeleteAsync(
                "/collections/1/items/1");
            Assert.Equal(HttpStatusCode.Unauthorized, removeQuote.StatusCode);
        });
    }

    [Fact]
    public async Task CreateQuote_WithExpiredAccessToken_ReturnsUnauthorized()
    {
        await WithApiAsync(async (client, signingKey, _, _, _) =>
        {
            SetBearerToken(
                client,
                signingKey,
                subject: "1",
                expiresAt: DateTime.UtcNow.AddMinutes(-1));

            using var response = await client.PostAsJsonAsync(
                "/api/quotes", new { author = "Test author", text = "Test quote" });

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        });
    }

    [Fact]
    public async Task CreateQuote_WithEntraAccessToken_ReturnsOk()
    {
        await WithApiAsync(async (client, _, tenantId, apiClientId, entraSigningKey) =>
        {
            SetEntraBearerToken(client, entraSigningKey, tenantId, apiClientId);

            using var response = await client.PostAsJsonAsync(
                "/api/quotes", new { author = "SPA user", text = "Entra quote" });

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        });
    }

    private static async Task WithApiAsync(
        Func<HttpClient, SymmetricSecurityKey, Guid, Guid, SymmetricSecurityKey, Task> test)
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var keyBytes = RandomNumberGenerator.GetBytes(32);
        var signingKey = new SymmetricSecurityKey(keyBytes);
        var entraSigningKey = new SymmetricSecurityKey(
            RandomNumberGenerator.GetBytes(32))
        {
            KeyId = "test-entra-signing-key"
        };
        var tenantId = Guid.NewGuid();
        var apiClientId = Guid.NewGuid();
        var entraIssuer = $"https://login.microsoftonline.com/{tenantId}/v2.0";
        var entraConfiguration = new OpenIdConnectConfiguration
        {
            Issuer = entraIssuer
        };
        entraConfiguration.SigningKeys.Add(entraSigningKey);

        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");

        builder.Configuration["Jwt:SigningKey"] = Convert.ToBase64String(keyBytes);
        builder.Configuration["Entra:TenantId"] = tenantId.ToString();
        builder.Configuration["Entra:ApiClientId"] = apiClientId.ToString();

        builder.Services.AddInfrastructure();
        builder.Services.RemoveAll<DbContextOptions<QuotesDbContext>>();
        builder.Services.RemoveAll<IDbContextOptionsConfiguration<QuotesDbContext>>();
        builder.Services.AddDbContext<QuotesDbContext>(
            options => options.UseSqlite(connection));
        builder.Services.AddSingleton<IClock, SystemClock>();
        builder.Services.AddJwtAuth(builder.Configuration);
        builder.Services.PostConfigure<JwtBearerOptions>("Entra", options =>
        {
            options.Authority = null;
            options.ConfigurationManager =
                new StaticConfigurationManager<OpenIdConnectConfiguration>(
                    entraConfiguration);
        });

        await using var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapQuoteEndpoints();
        app.MapCollectionEndpoints();

        await using (var scope = app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<QuotesDbContext>();
            await db.Database.EnsureCreatedAsync();
        }

        await app.StartAsync();

        using var client = new HttpClient
        {
            BaseAddress = new Uri(app.Urls.Single()),
            Timeout = TimeSpan.FromSeconds(10)
        };

        await test(client, signingKey, tenantId, apiClientId, entraSigningKey);
    }

    private static void SetBearerToken(
        HttpClient client,
        SymmetricSecurityKey signingKey,
        string? subject,
        DateTime? expiresAt = null)
    {
        var claims = new List<Claim>();

        if (subject is not null)
        {
            claims.Add(new Claim(JwtRegisteredClaimNames.Sub, subject));
        }

        var token = new JwtSecurityToken(
            issuer: "QuotesApi",
            audience: "QuotesApi",
            claims: claims,
            expires: expiresAt ?? DateTime.UtcNow.AddMinutes(5),
            signingCredentials: new SigningCredentials(
                signingKey, SecurityAlgorithms.HmacSha256));

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", new JwtSecurityTokenHandler().WriteToken(token));
    }

    private static void SetEntraBearerToken(
        HttpClient client,
        SymmetricSecurityKey signingKey,
        Guid tenantId,
        Guid apiClientId)
    {
        var issuer = $"https://login.microsoftonline.com/{tenantId}/v2.0";
        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: apiClientId.ToString(),
            claims: new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, "entra-user"),
                new Claim("scp", "access_as_user")
            },
            expires: DateTime.UtcNow.AddMinutes(5),
            signingCredentials: new SigningCredentials(
                signingKey, SecurityAlgorithms.HmacSha256));

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", new JwtSecurityTokenHandler().WriteToken(token));
    }
}