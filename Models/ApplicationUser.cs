using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace Models
{
    public class ApplicationUser : IdentityUser<int>
    {
        [MaxLength(100)]
        public string? FirstName { get; set; }
        
        [MaxLength(100)]
        public string? LastName { get; set; }
        
        [MaxLength(20)]
        public string? DocumentNumber { get; set; }
        
        public string? Avatar { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime? CreatedAt { get; set; }

        // Relación con informes (si necesitas asociar usuarios con informes)
        public virtual ICollection<InformeModel>? Informes { get; set; }
        
        // Relación con tokens de refresh
        public virtual ICollection<RefreshToken>? RefreshTokens { get; set; }
    }


    public class ApplicationRole : IdentityRole<int>
    {
        [MaxLength(500)]
        public string? Description { get; set; }
        
        public DateTime? CreatedAt { get; set; }
        
        public bool IsActive { get; set; } = true;
    }
}