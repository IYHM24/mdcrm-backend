using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace EntityF
{
    public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext(string[] args)
        {
            var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
            
            // Usar la connection string por defecto para migraciones
            optionsBuilder.UseNpgsql("Host=localhost;Port=5432;Database=mdcrm_db;Username=mdcrm;Password=mdcrmpass");
            
            return new AppDbContext(optionsBuilder.Options);
        }
    }
}