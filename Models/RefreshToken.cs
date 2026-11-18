namespace UserManagement.Models;

public class RefreshToken
{
    public int Id { get; set; }
    public string TokenHash { get; set; } = default!;   // only the hash is stored
    public DateTime ExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? RevokedAt { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = default!;

    public bool IsActive => RevokedAt == null && DateTime.UtcNow < ExpiresAt;
}
