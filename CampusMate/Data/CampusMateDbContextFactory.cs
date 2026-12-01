using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CampusMate.Data;

/// <summary>
/// Allows EF Core CLI tools (dotnet ef migrations/database) to create CampusMateDbContext at design time
/// without launching the Avalonia desktop UI.
/// </summary>
public sealed class CampusMateDbContextFactory : IDesignTimeDbContextFactory<CampusMateDbContext>
{
    public CampusMateDbContext CreateDbContext(string[] args)
    {
        var pathProvider = new DatabasePathProvider();
        pathProvider.EnsureDirectoryExists();

        var optionsBuilder = new DbContextOptionsBuilder<CampusMateDbContext>();
        optionsBuilder.UseSqlite(pathProvider.GetConnectionString())
            .AddInterceptors(SqliteHardeningInterceptor.Instance);

        return new CampusMateDbContext(optionsBuilder.Options);
    }
}
