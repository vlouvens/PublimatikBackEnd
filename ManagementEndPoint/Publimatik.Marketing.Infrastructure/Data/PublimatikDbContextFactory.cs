using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using System.IO;

namespace Publimatik.Marketing.Infrastructure.Data;

/// <summary>
/// Factory design-time pour les commandes 'dotnet ef' afin d'unifier la configuration
/// et d'ignorer le PendingModelChangesWarning en environnement de développement.
/// </summary>
public class PublimatikDbContextFactory : IDesignTimeDbContextFactory<PublimatikDbContext>
{
    public PublimatikDbContext CreateDbContext(string[] args)
    {
        // Recherche du répertoire racine (dossier contenant la solution)
        var basePath = Directory.GetCurrentDirectory();
        // On tente de remonter si on est dans le projet Infrastructure/Migrations
        if (!File.Exists(Path.Combine(basePath, "appsettings.json")))
        {
            // Cherche l'API (startup project) pour récupérer appsettings
            var apiPath = Path.Combine(basePath, "..", "..", "Publimatik.GestionMarketing.Api");
            if (File.Exists(Path.Combine(apiPath, "appsettings.json")))
            {
                basePath = Path.GetFullPath(apiPath);
            }
        }

        var config = new ConfigurationBuilder()
            .SetBasePath(basePath)
            .AddJsonFile("appsettings.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var connStr = config.GetConnectionString("DefaultConnection")
            ?? "Host=localhost;Port=5432;Database=publimatik_dev;Username=postgres;Password=admin252;";

        var optionsBuilder = new DbContextOptionsBuilder<PublimatikDbContext>();
        optionsBuilder.UseNpgsql(connStr, npgsql =>
        {
            npgsql.EnableRetryOnFailure(3);
            npgsql.CommandTimeout(30);
        });

        // Important: ignorer le PendingModelChangesWarning pour éviter promotion en exception
        optionsBuilder.ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning));

        return new PublimatikDbContext(optionsBuilder.Options);
    }
}
