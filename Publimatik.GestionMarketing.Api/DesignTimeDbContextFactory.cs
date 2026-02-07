using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Publimatik.Marketing.Infrastructure.Data;
using Publimatik.GestionMarketing.Api.Extensions;

namespace Publimatik.GestionMarketing.Api
{
    public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<PublimatikDbContext>
    {
        public PublimatikDbContext CreateDbContext(string[] args)
        {
            // Définir l'environnement de développement pour les outils EF
            Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Development");
        
            // Charger explicitement le fichier .env.development
            var envFile = Path.Combine(Directory.GetCurrentDirectory(), ".env.development");
            if (File.Exists(envFile))
            {
                DotNetEnv.Env.Load(envFile);
                Console.WriteLine($"✅ Fichier d'environnement chargé: {envFile}");
            }
            else
            {
                Console.WriteLine($"⚠️  Fichier d'environnement non trouvé: {envFile}");
            }

            var configuration = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json")
                .AddJsonFile($"appsettings.Development.json", optional: true)
                .AddEnvironmentVariables()
                .Build();

            var optionsBuilder = new DbContextOptionsBuilder<PublimatikDbContext>();
        
            // Utiliser notre extension pour configurer la base de données
            optionsBuilder.BuildConnectionStrings(configuration);

            return new PublimatikDbContext(optionsBuilder.Options);
        }
    }
}
