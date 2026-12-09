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
    private const int AccessTokenLifetimeSeconds = 900;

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
        app.MapPost("/api/auth/refresh", RefreshAsync).AllowAnonymous();
        app.MapPost("/api/auth/logout", LogoutAsync).AllowAnonymous();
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

        var refreshTokenBytes = RandomNumberGenerator.GetBytes(32);
        var refreshToken = Convert.ToBase64String(refreshTokenBytes);
        var refreshTokenHash = Convert.ToHexString(SHA256.HashData(refreshTokenBytes));

        db.RefreshTokens.Add(new RefreshToken
        {
            Token = refreshTokenHash,
            UserId = user.Id,
            ExpiresAt = DateTime.UtcNow.AddDays(7)
        });

        await db.SaveChangesAsync(cancellationToken);

        return Results.Ok(new
        {
            access_token = new JwtSecurityTokenHandler().WriteToken(token),
            refresh_token = refreshToken,
            expires_in = AccessTokenLifetimeSeconds
        });
    }

    private static async Task<IResult> RefreshAsync(
    RefreshRequest request,
    QuotesDbContext db,
    SymmetricSecurityKey key,
    ILoggerFactory loggerFactory,
    CancellationToken cancellationToken)
    {
        var tokenBytes = new byte[32];

        if (string.IsNullOrWhiteSpace(request.RefreshToken) ||
            !Convert.TryFromBase64String(request.RefreshToken, tokenBytes, out var bytesWritten) ||
            bytesWritten != tokenBytes.Length)
        {
            return Results.Unauthorized();
        }

        var tokenHash = Convert.ToHexString(SHA256.HashData(tokenBytes));
        var now = DateTime.UtcNow;

        var newTokenBytes = RandomNumberGenerator.GetBytes(32);
        var newTokenHash = Convert.ToHexString(SHA256.HashData(newTokenBytes));

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var updated = await db.RefreshTokens
            .Where(token => token.Token == tokenHash &&
                            token.RevokedAt == null &&
                            token.ReplacedByToken == null &&
                            token.ExpiresAt > now)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(token => token.RevokedAt, now)
                .SetProperty(token => token.ReplacedByToken, newTokenHash),
                cancellationToken);

        var previousToken = await db.RefreshTokens.SingleOrDefaultAsync(
            token => token.Token == tokenHash, cancellationToken);

        if (updated == 0)
        {
            if (previousToken?.ReplacedByToken is { } replacementHash)
            {
                var userId = previousToken.UserId;
                string? nextHash = replacementHash;

                // Earlier tokens were already revoked during rotation.
                // Follow the replacements to revoke the rest of this family.
                while (nextHash is not null)
                {
                    var replacement = await db.RefreshTokens.SingleOrDefaultAsync(
                        token => token.Token == nextHash && token.UserId == userId,
                        cancellationToken);

                    if (replacement is null)
                    {
                        break;
                    }

                    replacement.RevokedAt ??= now;
                    nextHash = replacement.ReplacedByToken;
                }

                await db.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                loggerFactory.CreateLogger(nameof(JwtAuth)).LogWarning(
                    "Refresh token reuse detected for user {UserId}. Token family revoked.",
                    userId);
            }

            return Results.Unauthorized();
        }

        db.RefreshTokens.Add(new RefreshToken
        {
            Token = newTokenHash,
            UserId = previousToken!.UserId,
            ExpiresAt = now.AddDays(7)
        });

        var accessToken = new JwtSecurityToken(
            issuer: Issuer,
            audience: Audience,
            claims: new[]
            {
            new Claim(JwtRegisteredClaimNames.Sub, previousToken.UserId.ToString())
            },
            expires: now.AddSeconds(AccessTokenLifetimeSeconds),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Results.Ok(new
        {
            access_token = new JwtSecurityTokenHandler().WriteToken(accessToken),
            refresh_token = Convert.ToBase64String(newTokenBytes),
            expires_in = AccessTokenLifetimeSeconds
        });
    }

    private static async Task<IResult> LogoutAsync(
    RefreshRequest request,
    QuotesDbContext db,
    CancellationToken cancellationToken)
    {
        var tokenBytes = new byte[32];

        if (string.IsNullOrWhiteSpace(request.RefreshToken) ||
            !Convert.TryFromBase64String(request.RefreshToken, tokenBytes, out var bytesWritten) ||
            bytesWritten != tokenBytes.Length)
        {
            return Results.BadRequest();
        }

        var tokenHash = Convert.ToHexString(SHA256.HashData(tokenBytes));
        var now = DateTime.UtcNow;

        await db.RefreshTokens
            .Where(token => token.Token == tokenHash && token.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(token => token.RevokedAt, now),
                cancellationToken);

        return Results.NoContent();
    }
}

public sealed record LoginRequest(string? Email, string? Password);
public sealed record RefreshRequest(string? RefreshToken);