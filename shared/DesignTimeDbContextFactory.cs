using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace AlRiwaf.Data;

public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        var cs = Environment.GetEnvironmentVariable("ALRIWAF_CONNECTION")
                 ?? "Host=127.0.0.1;Port=5432;Database=alriwaf;Username=postgres";
        optionsBuilder.UseNpgsql(cs);
        return new AppDbContext(optionsBuilder.Options);
    }
}
