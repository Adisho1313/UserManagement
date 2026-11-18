using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using UserManagement.Data;
using UserManagement.Dtos;
using UserManagement.Models;

namespace UserManagement.Services;

public interface IAuthService
{
    Task<(bool Ok, string? Error)> RegisterAsync(RegisterRequest req);
    Task<(AuthResponse? Result, string? Error)> LoginAsync(LoginRequest req);
    Task<(AuthResponse? Result, string? Error)> RefreshAsync(string refreshToken);
    Task LogoutAsync(string refreshToken);
}

public class AuthService(AppDbContext db, ITokenService tokens, IConfiguration config) : IAuthService
{
    private const int MaxFailedAttempts = 5;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    public async Task<(bool Ok, string? Error)> RegisterAsync(RegisterRequest req)
    {
        var email = req.Email.ToLowerInvariant();
        if (await db.Users.AnyAsync(u => u.Username == req.Username || u.Email == email))
            return (false, "Username or email already in use.");

        var user = new User
        {
            Username = req.Username,
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password)
        };
        user.UserRoles.Add(new UserRole { RoleId = 3 }); // default role: User
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(AuthResponse? Result, string? Error)> LoginAsync(LoginRequest req)
    {
        var user = await LoadUser(u => u.Username == req.Username);

        // Same generic message for unknown user / wrong password to avoid user enumeration.
        const string invalid = "Invalid username or password.";
        if (user is null) return (null, invalid);
        if (!user.IsActive) return (null, "Account is disabled.");
        if (user.LockoutEnd is { } end && end > DateTime.UtcNow)
            return (null, $"Account locked. Try again after {end:u}.");

        if (!BCrypt.Net.BCrypt.Verify(req.Password, user.PasswordHash))
        {
            user.FailedLoginAttempts++;
            if (user.FailedLoginAttempts >= MaxFailedAttempts)
            {
                user.LockoutEnd = DateTime.UtcNow.Add(LockoutDuration);
                user.FailedLoginAttempts = 0;
            }
            await db.SaveChangesAsync();
            return (null, invalid);
        }

        user.FailedLoginAttempts = 0;
        user.LockoutEnd = null;
        return (await IssueTokens(user), null);
    }

    public async Task<(AuthResponse? Result, string? Error)> RefreshAsync(string refreshToken)
    {
        var hash = tokens.Hash(refreshToken);
        var stored = await db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash);
        if (stored is null || !stored.IsActive) return (null, "Invalid refresh token.");

        var user = await LoadUser(u => u.Id == stored.UserId);
        if (user is null || !user.IsActive) return (null, "Invalid refresh token.");

        stored.RevokedAt = DateTime.UtcNow; // rotate: old token is single-use
        return (await IssueTokens(user), null);
    }

    public async Task LogoutAsync(string refreshToken)
    {
        var hash = tokens.Hash(refreshToken);
        var stored = await db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash);
        if (stored is { RevokedAt: null })
        {
            stored.RevokedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
        }
    }

    private Task<User?> LoadUser(Expression<Func<User, bool>> predicate) =>
        db.Users.Include(u => u.UserRoles).ThenInclude(ur => ur.Role).FirstOrDefaultAsync(predicate);

    private async Task<AuthResponse> IssueTokens(User user)
    {
        var (access, expires) = tokens.CreateAccessToken(user);
        var refresh = tokens.GenerateRefreshToken();
        var days = int.Parse(config["Jwt:RefreshTokenDays"] ?? "7");

        db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = tokens.Hash(refresh),
            ExpiresAt = DateTime.UtcNow.AddDays(days)
        });
        await db.SaveChangesAsync();
        return new AuthResponse(access, refresh, expires);
    }
}
