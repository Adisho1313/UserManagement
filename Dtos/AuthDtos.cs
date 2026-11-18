using System.ComponentModel.DataAnnotations;

namespace UserManagement.Dtos;

public record RegisterRequest(
    [Required, StringLength(50, MinimumLength = 3)] string Username,
    [Required, EmailAddress] string Email,
    [Required, StringLength(100, MinimumLength = 8)] string Password);

public record LoginRequest([Required] string Username, [Required] string Password);

public record RefreshRequest([Required] string RefreshToken);

public record AuthResponse(string AccessToken, string RefreshToken, DateTime AccessTokenExpiresAt);

public record UserDto(int Id, string Username, string Email, bool IsActive, IEnumerable<string> Roles);

public record AssignRoleRequest([Required] string Role);
