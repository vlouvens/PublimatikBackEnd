using DotNetEnv;
using Microsoft.EntityFrameworkCore;

namespace Publimatik.GestionMarketing.Api.Extensions;

/// <summary>
/// Extension pour la configuration des variables d'environnement
/// </summary>
public static class EnvironmentConfigurationExtensions
{
    /// <summary>
    /// Configure les variables d'environnement en chargeant le fichier .env approprié
    /// </summary>
    /// <param name="builder">Le WebApplicationBuilder</param>
    /// <returns>Le WebApplicationBuilder configuré</returns>
    public static WebApplicationBuilder ConfigureEnvironmentVariables(this WebApplicationBuilder builder)
    {
        var environment = builder.Environment.EnvironmentName;
        var envFile = GetEnvironmentFile(environment);
        
        // Chargement du fichier .env spécifique à l'environnement
        if (File.Exists(envFile))
        {
            Env.Load(envFile);
            Console.WriteLine($"✅ Fichier d'environnement chargé: {envFile}");
        }
        else
        {
            Console.WriteLine($"⚠️  Fichier d'environnement non trouvé: {envFile}");
            
            // Fallback sur le fichier .env.development si le fichier spécifique n'existe pas
            var fallbackFile = ".env.development";
            if (File.Exists(fallbackFile))
            {
                Env.Load(fallbackFile);
                Console.WriteLine($"✅ Fichier d'environnement de fallback chargé: {fallbackFile}");
            }
            else
            {
                Console.WriteLine("❌ Aucun fichier d'environnement trouvé. Utilisation des variables système.");
            }
        }
        
        // Ajouter les variables d'environnement à la configuration
        builder.Configuration.AddEnvironmentVariables();
        
        // Construire manuellement les chaînes de connexion
        BuildConnectionStrings(builder.Configuration);
        
        // Construire manuellement les configurations sensibles
        BuildSensitiveConfigurations(builder.Configuration);
        
        return builder;
    }
    
    /// <summary>
    /// Construit les chaînes de connexion à partir des variables d'environnement
    /// </summary>
    private static void BuildConnectionStrings(IConfiguration configuration)
    {
        var connectionStrings = new Dictionary<string, string>();
        
        // Vérifier le type de base de données
        var dbType = Environment.GetEnvironmentVariable("DB_TYPE")?.ToLower() ?? "postgresql";
        
        if (dbType == "sqlite")
        {
            // Configuration SQLite pour développement
            var sqliteConnection = Environment.GetEnvironmentVariable("DB_CONNECTION_STRING");
            if (!string.IsNullOrEmpty(sqliteConnection))
            {
                connectionStrings["DefaultConnection"] = sqliteConnection;
                Console.WriteLine("🗃️ Configuration base de données : SQLite (développement)");
            }
        }
        else
        {
            // Construction de la chaîne de connexion PostgreSQL
            var dbUserId = Environment.GetEnvironmentVariable("DB_USER_ID");
            var dbPassword = Environment.GetEnvironmentVariable("DB_PASSWORD");
            var dbServer = Environment.GetEnvironmentVariable("DB_SERVER");
            var dbPort = Environment.GetEnvironmentVariable("DB_PORT");
            var dbName = Environment.GetEnvironmentVariable("DB_NAME");
            
            if (!string.IsNullOrEmpty(dbUserId) && !string.IsNullOrEmpty(dbPassword) && 
                !string.IsNullOrEmpty(dbServer) && !string.IsNullOrEmpty(dbPort) && !string.IsNullOrEmpty(dbName))
            {
                connectionStrings["DefaultConnection"] = $"User Id={dbUserId};Password={dbPassword};Server={dbServer};Port={dbPort};Database={dbName}";
                Console.WriteLine("🐘 Configuration base de données : PostgreSQL (staging/production)");
            }
        }
        
        // Redis
        var redisConnection = Environment.GetEnvironmentVariable("REDIS_CONNECTION_STRING");
        if (!string.IsNullOrEmpty(redisConnection))
        {
            connectionStrings["Redis"] = redisConnection;
        }
        
        // RabbitMQ
        var rabbitMqConnection = Environment.GetEnvironmentVariable("RABBITMQ_CONNECTION_STRING");
        if (!string.IsNullOrEmpty(rabbitMqConnection))
        {
            connectionStrings["RabbitMQ"] = rabbitMqConnection;
        }
        
        // Ajouter les chaînes de connexion à la configuration
        foreach (var kvp in connectionStrings)
        {
            configuration[$"ConnectionStrings:{kvp.Key}"] = kvp.Value;
        }
    }
    
    /// <summary>
    /// Construit les configurations sensibles à partir des variables d'environnement
    /// </summary>
    private static void BuildSensitiveConfigurations(IConfiguration configuration)
    {
        // Configuration JWT
        var jwtSecretKey = Environment.GetEnvironmentVariable("JWT_SECRET_KEY");
        if (!string.IsNullOrEmpty(jwtSecretKey))
        {
            configuration["Jwt:SecretKey"] = jwtSecretKey;
        }
        
        // Configuration Stripe
        var stripePublishableKey = Environment.GetEnvironmentVariable("STRIPE_PUBLISHABLE_KEY");
        var stripeSecretKey = Environment.GetEnvironmentVariable("STRIPE_SECRET_KEY");
        var stripeWebhookSecret = Environment.GetEnvironmentVariable("STRIPE_WEBHOOK_SECRET");
        
        if (!string.IsNullOrEmpty(stripePublishableKey))
        {
            configuration["Stripe:PublishableKey"] = stripePublishableKey;
        }
        
        if (!string.IsNullOrEmpty(stripeSecretKey))
        {
            configuration["Stripe:SecretKey"] = stripeSecretKey;
        }
        
        if (!string.IsNullOrEmpty(stripeWebhookSecret))
        {
            configuration["Stripe:WebhookSecret"] = stripeWebhookSecret;
        }
        
        // Plans Stripe
        var planIds = new Dictionary<string, string>
        {
            ["Stripe:Plans:Free:PriceId"] = Environment.GetEnvironmentVariable("STRIPE_PLAN_FREE_PRICE_ID") ?? "",
            ["Stripe:Plans:Basic:Monthly:PriceId"] = Environment.GetEnvironmentVariable("STRIPE_PLAN_BASIC_MONTHLY_PRICE_ID") ?? "",
            ["Stripe:Plans:Basic:Yearly:PriceId"] = Environment.GetEnvironmentVariable("STRIPE_PLAN_BASIC_YEARLY_PRICE_ID") ?? "",
            ["Stripe:Plans:Pro:Monthly:PriceId"] = Environment.GetEnvironmentVariable("STRIPE_PLAN_PRO_MONTHLY_PRICE_ID") ?? "",
            ["Stripe:Plans:Pro:Yearly:PriceId"] = Environment.GetEnvironmentVariable("STRIPE_PLAN_PRO_YEARLY_PRICE_ID") ?? "",
            ["Stripe:Plans:Enterprise:Monthly:PriceId"] = Environment.GetEnvironmentVariable("STRIPE_PLAN_ENTERPRISE_MONTHLY_PRICE_ID") ?? "",
            ["Stripe:Plans:Enterprise:Yearly:PriceId"] = Environment.GetEnvironmentVariable("STRIPE_PLAN_ENTERPRISE_YEARLY_PRICE_ID") ?? ""
        };
        
        foreach (var kvp in planIds)
        {
            if (!string.IsNullOrEmpty(kvp.Value))
            {
                configuration[kvp.Key] = kvp.Value;
            }
        }
        
        // Configuration RabbitMQ
        var rabbitMqHost = Environment.GetEnvironmentVariable("RABBITMQ_HOST");
        var rabbitMqPort = Environment.GetEnvironmentVariable("RABBITMQ_PORT");
        var rabbitMqUsername = Environment.GetEnvironmentVariable("RABBITMQ_USERNAME");
        var rabbitMqPassword = Environment.GetEnvironmentVariable("RABBITMQ_PASSWORD");
        var rabbitMqMgmtUsername = Environment.GetEnvironmentVariable("RABBITMQ_MANAGEMENT_USERNAME");
        var rabbitMqMgmtPassword = Environment.GetEnvironmentVariable("RABBITMQ_MANAGEMENT_PASSWORD");
        
        if (!string.IsNullOrEmpty(rabbitMqHost))
        {
            configuration["RabbitMQ:Host"] = rabbitMqHost;
        }
        
        if (!string.IsNullOrEmpty(rabbitMqPort))
        {
            configuration["RabbitMQ:Port"] = rabbitMqPort;
        }
        
        if (!string.IsNullOrEmpty(rabbitMqUsername))
        {
            configuration["RabbitMQ:Username"] = rabbitMqUsername;
        }
        
        if (!string.IsNullOrEmpty(rabbitMqPassword))
        {
            configuration["RabbitMQ:Password"] = rabbitMqPassword;
        }
        
        if (!string.IsNullOrEmpty(rabbitMqMgmtUsername))
        {
            configuration["RabbitMQ:ManagementUsername"] = rabbitMqMgmtUsername;
        }
        
        if (!string.IsNullOrEmpty(rabbitMqMgmtPassword))
        {
            configuration["RabbitMQ:ManagementPassword"] = rabbitMqMgmtPassword;
        }
    }
    
    /// <summary>
    /// Détermine le fichier .env à utiliser selon l'environnement
    /// </summary>
    /// <param name="environment">Le nom de l'environnement</param>
    /// <returns>Le chemin vers le fichier .env</returns>
    private static string GetEnvironmentFile(string environment)
    {
        return environment.ToLower() switch
        {
            "development" => ".env.development",
            "staging" => ".env.staging",
            "production" => ".env.production",
            _ => ".env.development" // Fallback par défaut
        };
    }
    
    /// <summary>
    /// Valide que toutes les variables d'environnement requises sont présentes
    /// </summary>
    /// <param name="configuration">La configuration</param>
    /// <returns>True si toutes les variables sont présentes, False sinon</returns>
    public static bool ValidateRequiredEnvironmentVariables(this IConfiguration configuration)
    {
        var dbType = Environment.GetEnvironmentVariable("DB_TYPE")?.ToLower() ?? "postgresql";
        var missingVariables = new List<string>();
        
        // Variables communes requises
        var commonRequiredVariables = new[]
        {
            "REDIS_CONNECTION_STRING",
            "RABBITMQ_CONNECTION_STRING", 
            "JWT_SECRET_KEY",
            "STRIPE_PUBLISHABLE_KEY",
            "STRIPE_SECRET_KEY"
        };
        
        // Variables spécifiques à la base de données
        List<string> dbRequiredVariables;
        
        if (dbType == "sqlite")
        {
            dbRequiredVariables = new List<string> { "DB_CONNECTION_STRING" };
            Console.WriteLine("🗃️ Validation pour base de données SQLite");
        }
        else
        {
            dbRequiredVariables = new List<string>
            {
                "DB_USER_ID",
                "DB_PASSWORD", 
                "DB_SERVER",
                "DB_PORT",
                "DB_NAME"
            };
            Console.WriteLine("🐘 Validation pour base de données PostgreSQL");
        }
        
        // Validation des variables communes
        foreach (var variable in commonRequiredVariables)
        {
            var value = Environment.GetEnvironmentVariable(variable);
            if (string.IsNullOrWhiteSpace(value))
            {
                missingVariables.Add(variable);
            }
        }
        
        // Validation des variables de base de données
        foreach (var variable in dbRequiredVariables)
        {
            var value = Environment.GetEnvironmentVariable(variable);
            if (string.IsNullOrWhiteSpace(value))
            {
                missingVariables.Add(variable);
            }
        }
        
        if (missingVariables.Any())
        {
            Console.WriteLine("❌ Variables d'environnement manquantes:");
            foreach (var missing in missingVariables)
            {
                Console.WriteLine($"   - {missing}");
            }
            return false;
        }
        
        Console.WriteLine("✅ Toutes les variables d'environnement requises sont présentes");
        return true;
    }

    /// <summary>
    /// Configure le DbContext avec la base de données appropriée selon l'environnement
    /// </summary>
    /// <param name="optionsBuilder">Le DbContextOptionsBuilder à configurer</param>
    /// <param name="configuration">La configuration contenant les chaînes de connexion</param>
    public static void BuildConnectionStrings(this DbContextOptionsBuilder optionsBuilder, IConfiguration? configuration = null)
    {
        // Vérifier le type de base de données
        var dbType = Environment.GetEnvironmentVariable("DB_TYPE")?.ToLower() ?? "postgresql";
        
        if (dbType == "sqlite")
        {
            // Configuration SQLite pour développement
            var sqliteConnection = Environment.GetEnvironmentVariable("DB_CONNECTION_STRING");
            if (!string.IsNullOrEmpty(sqliteConnection))
            {
                optionsBuilder.UseSqlite(sqliteConnection);
                Console.WriteLine("🗃️ Configuration base de données : SQLite (développement)");
            }
            else
            {
                // Fallback par défaut
                optionsBuilder.UseSqlite("Data Source=publimatik_dev.db");
                Console.WriteLine("🗃️ Configuration base de données : SQLite (défaut)");
            }
        }
        else
        {
            // Construction de la chaîne de connexion PostgreSQL
            var dbUserId = Environment.GetEnvironmentVariable("DB_USER_ID");
            var dbPassword = Environment.GetEnvironmentVariable("DB_PASSWORD");
            var dbServer = Environment.GetEnvironmentVariable("DB_SERVER");
            var dbPort = Environment.GetEnvironmentVariable("DB_PORT");
            var dbName = Environment.GetEnvironmentVariable("DB_NAME");
            
            if (!string.IsNullOrEmpty(dbUserId) && !string.IsNullOrEmpty(dbPassword) && 
                !string.IsNullOrEmpty(dbServer) && !string.IsNullOrEmpty(dbPort) && !string.IsNullOrEmpty(dbName))
            {
                var connectionString = $"User Id={dbUserId};Password={dbPassword};Server={dbServer};Port={dbPort};Database={dbName}";
                optionsBuilder.UseNpgsql(connectionString);
                Console.WriteLine("🐘 Configuration base de données : PostgreSQL (staging/production)");
            }
        }
    }
}
