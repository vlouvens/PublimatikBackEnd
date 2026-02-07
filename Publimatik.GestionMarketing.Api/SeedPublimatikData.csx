using Microsoft.EntityFrameworkCore;
using Publimatik.Marketing.Infrastructure.Data;
using Publimatik.Marketing.Domain.Entities;

Console.WriteLine("?? Script de Seed Publimatik - Démarrage...");

// Configuration de la base de données
var connectionString = "Data Source=publimatik_dev.db";
var options = new DbContextOptionsBuilder<PublimatikDbContext>()
    .UseSqlite(connectionString)
    .Options;

Console.WriteLine("?? Connexion à la base de données SQLite...");
using var context = new PublimatikDbContext(options);

try 
{
    // Vérifier que la base existe
    await context.Database.EnsureCreatedAsync();
    Console.WriteLine("? Base de données prête");

    // Seed Platforms
    var platformCount = await context.Platforms.CountAsync();
    if (platformCount == 0)
    {
        Console.WriteLine("?? Ajout des plateformes...");
        
        var platforms = new[]
        {
            new Platform
            {
                Id = new Guid("10000000-0000-0000-0000-000000000001"),
                Name = "Facebook",
                Description = "Réseau social Facebook pour partager du contenu avec vos amis et followers",
                IsActive = true,
                CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                UpdatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Platform
            {
                Id = new Guid("10000000-0000-0000-0000-000000000002"),
                Name = "Twitter",
                Description = "Plateforme de microblogging Twitter (X) pour des messages courts et engageants",
                IsActive = true,
                CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                UpdatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Platform
            {
                Id = new Guid("10000000-0000-0000-0000-000000000003"),
                Name = "LinkedIn",
                Description = "Réseau social professionnel LinkedIn pour le contenu business et corporate",
                IsActive = true,
                CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                UpdatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Platform
            {
                Id = new Guid("10000000-0000-0000-0000-000000000004"),
                Name = "Instagram",
                Description = "Plateforme visuelle Instagram pour le partage de photos et stories",
                IsActive = true,
                CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                UpdatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Platform
            {
                Id = new Guid("10000000-0000-0000-0000-000000000005"),
                Name = "TikTok",
                Description = "Plateforme de vidéos courtes TikTok pour du contenu viral et engageant",
                IsActive = true,
                CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                UpdatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Platform
            {
                Id = new Guid("10000000-0000-0000-0000-000000000006"),
                Name = "YouTube",
                Description = "Plateforme vidéo YouTube pour du contenu long-format et des chaînes",
                IsActive = true,
                CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                UpdatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            }
        };

        context.Platforms.AddRange(platforms);
        await context.SaveChangesAsync();
        Console.WriteLine($"? {platforms.Length} plateformes ajoutées");
    }
    else
    {
        Console.WriteLine($"?? {platformCount} plateformes déjà présentes");
    }

    // Seed SupportedLanguages
    var languageCount = await context.SupportedLanguages.CountAsync();
    if (languageCount == 0)
    {
        Console.WriteLine("?? Ajout des langues supportées...");
        
        var languages = new[]
        {
            new SupportedLanguage
            {
                Id = new Guid("20000000-0000-0000-0000-000000000001"),
                Code = "fr",
                Label = "Français",
                NativeName = "Français",
                IsActive = true,
                IsDefault = true,
                Direction = "ltr",
                DisplayOrder = 1,
                CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                UpdatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new SupportedLanguage
            {
                Id = new Guid("20000000-0000-0000-0000-000000000002"),
                Code = "en",
                Label = "English",
                NativeName = "English",
                IsActive = true,
                IsDefault = false,
                Direction = "ltr",
                DisplayOrder = 2,
                CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                UpdatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            }
        };

        context.SupportedLanguages.AddRange(languages);
        await context.SaveChangesAsync();
        Console.WriteLine($"? {languages.Length} langues supportées ajoutées");
    }
    else
    {
        Console.WriteLine($"?? {languageCount} langues déjà présentes");
    }

    // Seed GlobalSettings
    var settingsToAdd = new[]
    {
        new { Key = "DefaultPlatforms", Value = "[\"Facebook\", \"Twitter\", \"LinkedIn\", \"Instagram\", \"TikTok\", \"YouTube\"]", Description = "Liste des plateformes par défaut supportées par l'application", Type = "JSON" },
        new { Key = "DefaultLanguage", Value = "fr", Description = "Code de la langue par défaut de l'application", Type = "String" },
        new { Key = "SupportedLanguages", Value = "[\"fr\", \"en\"]", Description = "Liste des codes de langues supportées par l'application", Type = "JSON" },
        new { Key = "TrialDefaultDuration", Value = "7", Description = "Durée par défaut d'une période d'essai en jours", Type = "Int" },
        new { Key = "TrialAutoConversion", Value = "false", Description = "Indique si les essais doivent être automatiquement convertis en abonnements payants", Type = "Boolean" }
    };

    Console.WriteLine("?? Ajout des paramètres globaux...");
    var addedSettings = 0;

    foreach (var setting in settingsToAdd)
    {
        var exists = await context.GlobalSettings.AnyAsync(gs => gs.Key == setting.Key);
        if (!exists)
        {
            context.GlobalSettings.Add(new GlobalSetting
            {
                Key = setting.Key,
                Value = setting.Value,
                Description = setting.Description,
                Type = setting.Type,
                CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                UpdatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            });
            addedSettings++;
        }
    }

    if (addedSettings > 0)
    {
        await context.SaveChangesAsync();
        Console.WriteLine($"? {addedSettings} paramètres globaux ajoutés");
    }
    else
    {
        Console.WriteLine("?? Paramètres globaux déjà présents");
    }

    Console.WriteLine("?? Seed terminé avec succès !");
    
    // Afficher un résumé
    var totalPlatforms = await context.Platforms.CountAsync();
    var totalLanguages = await context.SupportedLanguages.CountAsync();
    var totalSettings = await context.GlobalSettings.CountAsync();
    
    Console.WriteLine("\n?? RÉSUMÉ DES DONNÉES:");
    Console.WriteLine($"   • Plateformes: {totalPlatforms}");
    Console.WriteLine($"   • Langues: {totalLanguages}");
    Console.WriteLine($"   • Paramètres: {totalSettings}");
}
catch (Exception ex)
{
    Console.WriteLine($"? Erreur lors du seed: {ex.Message}");
    Environment.Exit(1);
}