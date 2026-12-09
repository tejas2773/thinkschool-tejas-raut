using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using QuotesApi.Services;

namespace QuotesApi.Tests;

public class QuoteAuthorizationTests
{
    [Fact]
    public async Task CreateQuote_WithoutSubject_ReturnsForbidden()
    {
        await WithApiAsync(async (client, signingKey) =>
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
        await WithApiAsync(async (client, signingKey) =>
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

    private static async Task WithApiAsync(
        Func<HttpClient, SymmetricSecurityKey, Task> test)
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var keyBytes = RandomNumberGenerator.GetBytes(32);
        var signingKey = new SymmetricSecurityKey(keyBytes);

        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");

        builder.Configuration["Jwt:SigningKey"] = Convert.ToBase64String(keyBytes);
        builder.Configuration["Entra:TenantId"] = Guid.NewGuid().ToString();
        builder.Configuration["Entra:ApiClientId"] = Guid.NewGuid().ToString();

        builder.Services.AddInfrastructure();
        builder.Services.AddDbContext<QuotesDbContext>(
            options => options.UseSqlite(connection));
        builder.Services.AddSingleton<IClock, SystemClock>();
        builder.Services.AddJwtAuth(builder.Configuration);

        await using var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapQuoteEndpoints();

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

        await test(client, signingKey);
    }

    private static void SetBearerToken(
        HttpClient client,
        SymmetricSecurityKey signingKey,
        string? subject)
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
            expires: DateTime.UtcNow.AddMinutes(5),
            signingCredentials: new SigningCredentials(
                signingKey, SecurityAlgorithms.HmacSha256));

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", new JwtSecurityTokenHandler().WriteToken(token));
    }
}