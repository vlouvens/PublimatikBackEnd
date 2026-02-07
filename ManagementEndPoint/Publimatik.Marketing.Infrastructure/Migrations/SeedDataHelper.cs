using Microsoft.EntityFrameworkCore;
using Publimatik.Marketing.Infrastructure.Data;
using Publimatik.Marketing.Domain.Entities;

namespace Publimatik.Marketing.Infrastructure.Migrations;

public static class SeedDataHelper
{
    public static async Task SeedPlatformsAndTrialSettingsAsync(PublimatikDbContext context)
    {
        // Seed Platforms si elles n'existent pas déjà
        if (!await context.Platforms.AnyAsync())
        {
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
        }

        // Seed GlobalSettings pour les paramètres Trial si elles n'existent pas déjà
        var settingsToAdd = new[]
        {
            new { Key = "DefaultPlatforms", Value = "[\"Facebook\", \"Twitter\", \"LinkedIn\", \"Instagram\", \"TikTok\", \"YouTube\"]", Description = "Liste des plateformes par défaut supportées par l'application", Type = "JSON" },
            new { Key = "DefaultLanguage", Value = "fr", Description = "Code de la langue par défaut de l'application", Type = "String" },
            new { Key = "SupportedLanguages", Value = "[\"fr\", \"en\"]", Description = "Liste des codes de langues supportées par l'application", Type = "JSON" },
            new { Key = "TrialDefaultDuration", Value = "7", Description = "Durée par défaut d'une période d'essai en jours", Type = "Int" },
            new { Key = "TrialAutoConversion", Value = "false", Description = "Indique si les essais doivent être automatiquement convertis en abonnements payants", Type = "Boolean" }
        };

        foreach (var setting in settingsToAdd)
        {
            if (!await context.GlobalSettings.AnyAsync(gs => gs.Key == setting.Key))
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
            }
        }

        await context.SaveChangesAsync();
    }
}