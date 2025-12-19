using System.ComponentModel.DataAnnotations;

namespace Models
{
    public class RefreshToken
    {
        public int Id { get; set; }
        
        [Required]
        public string Token { get; set; } = string.Empty;
        
        public DateTime Expires { get; set; }
        
        public DateTime Created { get; set; }
        
        public string? CreatedByIp { get; set; }
        
        public DateTime? Revoked { get; set; }
        
        public string? RevokedByIp { get; set; }
        
        public string? ReplacedByToken { get; set; }
        
        public bool IsExpired => DateTime.UtcNow >= Expires;
        
        public bool IsRevoked => Revoked != null;
        
        public bool IsActive => !IsRevoked && !IsExpired;

        // Relación con usuario
        public int UserId { get; set; }
        public virtual ApplicationUser User { get; set; } = null!;
    }
}