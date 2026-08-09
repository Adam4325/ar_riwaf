using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AlRiwaf.Data;

public static class DependencyInjection
{
    public static IServiceCollection AddAlRiwafData(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString));
        return services;
    }

    public static async Task InitializeDatabaseAsync(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
        await DbSeeder.SeedAsync(db);
        await DbSeeder.SeedBazarAsync(db);
        await DbSeeder.SeedPpobAsync(db);
        await DbSeeder.SeedRideAsync(db);
        await DbSeeder.SeedJumatPetugasAsync(db);
        await DbSeeder.SeedKepengurusanMenuAsync(db);
        await DbSeeder.SeedSeoDefaultsAsync(db);
        await DbSeeder.SeedSiteBrandingAsync(db);
        await DbSeeder.SeedAdzanSoundsAsync(db);
    }
}
