using Microsoft.EntityFrameworkCore;
using Models;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;

namespace EntityF
{
    public class AppDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, int>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        public DbSet<InformeModel> Informe => Set<InformeModel>();
        public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configuración de la entidad InformeModel
            modelBuilder.Entity<InformeModel>(i =>
            {
                i.HasKey(p => p.Id);
                i.Property(p => p.Id).ValueGeneratedOnAdd();
                i.Property(p => p.Asegurado).HasMaxLength(250);
                i.Property(p => p.CC).HasMaxLength(15);
                i.Property(p => p.CreatedAt).HasDefaultValueSql("NOW()");
                
                // Configurar relación con ApplicationUser
                i.HasOne(p => p.CreatedByUser)
                 .WithMany(u => u.Informes)
                 .HasForeignKey(p => p.CreatedByUserId)
                 .OnDelete(DeleteBehavior.SetNull);
            });

            // Configuración de ApplicationUser
            modelBuilder.Entity<ApplicationUser>(u =>
            {
                u.Property(p => p.Email).HasMaxLength(320);
                u.Property(p => p.FirstName).HasMaxLength(200);
                u.Property(p => p.LastName).HasMaxLength(200);
                u.Property(p => p.DocumentNumber).HasMaxLength(20);
                u.Property(p => p.CreatedAt).HasDefaultValueSql("NOW()");

                // Índice único en Email
                u.HasIndex(p => p.Email).IsUnique().HasDatabaseName("IX_Usuarios_Email_Unique");
            });

            // Configuración de ApplicationRole
            modelBuilder.Entity<ApplicationRole>(r =>
            {
                r.Property(p => p.Description).HasMaxLength(500);
                r.Property(p => p.CreatedAt).HasDefaultValueSql("NOW()");

                //Indice unico nombre
                r.HasIndex(p => p.Name).IsUnique();
            });

            // Configuración de RefreshToken
            modelBuilder.Entity<RefreshToken>(rt =>
            {
                rt.HasKey(t => t.Id);
                rt.Property(t => t.Token).IsRequired().HasMaxLength(500);
                rt.Property(t => t.CreatedByIp).HasMaxLength(45); // IPv6 max length
                rt.Property(t => t.RevokedByIp).HasMaxLength(45);
                rt.Property(t => t.ReplacedByToken).HasMaxLength(500);
                
                // Relación con usuario
                rt.HasOne(t => t.User)
                  .WithMany(u => u.RefreshTokens)
                  .HasForeignKey(t => t.UserId)
                  .OnDelete(DeleteBehavior.Cascade);

                // Índices para optimización
                rt.HasIndex(t => t.Token).IsUnique();
                rt.HasIndex(t => t.UserId);
                rt.HasIndex(t => new { t.UserId, t.Expires });
            });

            // Configurar nombres de tablas de Identity en español (opcional)
            modelBuilder.Entity<ApplicationUser>().ToTable("Usuarios");
            modelBuilder.Entity<ApplicationRole>().ToTable("Roles");
            modelBuilder.Entity<IdentityUserRole<int>>().ToTable("UsuarioRoles");
            modelBuilder.Entity<IdentityUserClaim<int>>().ToTable("UsuarioClams");
            modelBuilder.Entity<IdentityUserLogin<int>>().ToTable("UsuarioLogins");
            modelBuilder.Entity<IdentityUserToken<int>>().ToTable("UsuarioTokens");
            modelBuilder.Entity<IdentityRoleClaim<int>>().ToTable("RoleClams");
        }
    }
}