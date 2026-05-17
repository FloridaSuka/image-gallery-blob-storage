using DotNetEnv;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ImageGallery.Api.Data;

public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        LoadDotEnvIfPresent();

        var connectionString = Environment.GetEnvironmentVariable("DATABASE_CONNECTION_STRING");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("DATABASE_CONNECTION_STRING is not configured.");
        }

        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        optionsBuilder.UseNpgsql(connectionString);

        return new AppDbContext(optionsBuilder.Options);
    }

    private static void LoadDotEnvIfPresent()
    {
        var currentDir = Directory.GetCurrentDirectory();
        for (var depth = 0; depth < 6; depth++)
        {
            var candidate = Path.Combine(currentDir, ".env");
            if (File.Exists(candidate))
            {
                try
                {
                    Env.Load(candidate);
                }
                catch
                {
                }

                return;
            }

            var parent = Directory.GetParent(currentDir);
            if (parent is null)
            {
                return;
            }

            currentDir = parent.FullName;
        }
    }
}
