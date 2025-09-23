using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;
using System.IO;

namespace fraudRuleEngineService.Data
{
    public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<FraudEngineDbContext>
    {
        public FraudEngineDbContext CreateDbContext(string[] args)
        {
            var optionsBuilder = new DbContextOptionsBuilder<FraudEngineDbContext>();
            
            // Build configuration to read from appsettings.json
            var configuration = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false)
                .AddJsonFile("appsettings.Development.json", optional: true)
                .Build();
            
            var connectionString = configuration.GetConnectionString("DefaultConnection");
            
            optionsBuilder.UseNpgsql(connectionString, options =>
            {
                options.MigrationsAssembly("fraudRuleEngineService");
            });

            return new FraudEngineDbContext(optionsBuilder.Options);
        }
    }
}