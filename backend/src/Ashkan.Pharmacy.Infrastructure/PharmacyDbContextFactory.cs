using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Ashkan.Pharmacy.Infrastructure;

/// <summary>
/// Keeps EF tooling independent from API startup secrets and external services.
/// The fallback is a model-design connection string only; migrations add/script
/// do not connect to SQL Server. Never use it to update a database.
/// </summary>
public sealed class PharmacyDbContextFactory : IDesignTimeDbContextFactory<PharmacyDbContext>
{
    public PharmacyDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ASHKAN_DESIGNTIME_CONNECTION")
            ?? Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Server=(local);Database=AshkanPharmacy_DesignTime;Integrated Security=True;TrustServerCertificate=True;";

        var options = new DbContextOptionsBuilder<PharmacyDbContext>()
            .UseSqlServer(connectionString, sql => sql.MigrationsAssembly(typeof(PharmacyDbContext).Assembly.FullName))
            .Options;

        return new PharmacyDbContext(options);
    }
}
