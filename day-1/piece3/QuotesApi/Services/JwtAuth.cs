using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace QuotesApi.Services;

public static class JwtAuth
{
    private const string Issuer = "QuotesApi";
    private const string Audience = "QuotesApi";
    private const int AccessTokenLifetimeSeconds = 300;

    public static void AddJwtAuth(
        this IServiceCollection services, IConfiguration configuration)
    {
        var configuredKey = configuration["Jwt:SigningKey"]
            ?? throw new InvalidOperationException("Set Jwt:SigningKey.");

        var keyBytes = Convert.FromBase64String(configuredKey);
        if (keyBytes.Length != 32)
        {
            throw new InvalidOperationException("Jwt:SigningKey must decode to 32 bytes.");
        }

        var key = new SymmetricSecurityKey(keyBytes);
        services.AddSingleton(key);

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.IncludeErrorDetails = true;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = Issuer,
                    ValidateAudience = true,
                    ValidAudience = Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = key,
                    ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero
                };
            });

        services.AddAuthorization();
    }

    public static void MapAuthEndpoints(this WebApplication app)
    {
        app.MapPost("/api/auth/login", LoginAsync).AllowAnonymous();
    }

    private static async Task<IResult> LoginAsync(
        LoginRequest request,
        QuotesDbContext db,
        SymmetricSecurityKey key,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email) ||
            string.IsNullOrEmpty(request.Password) ||
            System.Text.Encoding.UTF8.GetByteCount(request.Password) > 72)
        {
            return Results.Unauthorized();
        }

        var email = request.Email.Trim();
        var user = await db.Users.SingleOrDefaultAsync(
            user => user.Email == email, cancellationToken);

        if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            return Results.Unauthorized();
        }

        var token = new JwtSecurityToken(
            issuer: Issuer,
            audience: Audience,
            claims: new[] { new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()) },
            expires: DateTime.UtcNow.AddSeconds(AccessTokenLifetimeSeconds),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        return Results.Ok(new
        {
            access_token = new JwtSecurityTokenHandler().WriteToken(token),
            refresh_token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
            expires_in = AccessTokenLifetimeSeconds
        });
    }
}

public sealed record LoginRequest(string? Email, string? Password);