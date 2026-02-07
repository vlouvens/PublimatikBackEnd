using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Publimatik.Marketing.Infrastructure.Data;
using Publimatik.Marketing.Domain.Entities;

namespace Publimatik.GestionMarketing.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SeedController : ControllerBase
{
    private readonly PublimatikDbContext _context;
    private readonly ILogger<SeedController> _logger;

    public SeedController(PublimatikDbContext context, ILogger<SeedController> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Ajoute les données de seed initiales (Plateformes, Langues, Paramètres)
    /// </summary>
    [HttpPost("add-initial-data")]
    public async Task<IActionResult> AddInitialData()
    {
        try
        {
            _logger.LogInformation("?? Démarrage du seed des données initiales...");
            var result = new
            {
                PlatformsAdded = 0,
                LanguagesAdded = 0,
                SettingsAdded = 0,
                Messages = new List<string>()
            };

            // Seed Platforms
            var platformCount = await _context.Platforms.CountAsync();
            if (platformCount == 0)
            {
                _logger.LogInformation("?? Ajout des plateformes...");
                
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

                _context.Platforms.AddRange(platforms);
                await _context.SaveChangesAsync();
                result = result with { PlatformsAdded = platforms.Length };
                result.Messages.Add($"? {platforms.Length} plateformes ajoutées");
                _logger.LogInformation("? {Count} plateformes ajoutées", platforms.Length);
            }
            else
            {
                result.Messages.Add($"?? {platformCount} plateformes déjà présentes");
                _logger.LogInformation("?? {Count} plateformes déjà présentes", platformCount);
            }

            // Seed SupportedLanguages
            var languageCount = await _context.SupportedLanguages.CountAsync();
            if (languageCount == 0)
            {
                _logger.LogInformation("?? Ajout des langues supportées...");
                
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

                _context.SupportedLanguages.AddRange(languages);
                await _context.SaveChangesAsync();
                result = result with { LanguagesAdded = languages.Length };
                result.Messages.Add($"? {languages.Length} langues supportées ajoutées");
                _logger.LogInformation("? {Count} langues supportées ajoutées", languages.Length);
            }
            else
            {
                result.Messages.Add($"?? {languageCount} langues déjà présentes");
                _logger.LogInformation("?? {Count} langues déjà présentes", languageCount);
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

            _logger.LogInformation("?? Ajout des paramètres globaux...");
            var addedSettings = 0;

            foreach (var setting in settingsToAdd)
            {
                var exists = await _context.GlobalSettings.AnyAsync(gs => gs.Key == setting.Key);
                if (!exists)
                {
                    _context.GlobalSettings.Add(new GlobalSetting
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
                await _context.SaveChangesAsync();
                result = result with { SettingsAdded = addedSettings };
                result.Messages.Add($"? {addedSettings} paramètres globaux ajoutés");
                _logger.LogInformation("? {Count} paramètres globaux ajoutés", addedSettings);
            }
            else
            {
                result.Messages.Add("?? Paramètres globaux déjà présents");
                _logger.LogInformation("?? Paramètres globaux déjà présents");
            }

            // Récapitulatif final
            var totalPlatforms = await _context.Platforms.CountAsync();
            var totalLanguages = await _context.SupportedLanguages.CountAsync();
            var totalSettings = await _context.GlobalSettings.CountAsync();
            
            result.Messages.Add("?? Seed terminé avec succès !");
            result.Messages.Add($"?? RÉSUMÉ: {totalPlatforms} plateformes, {totalLanguages} langues, {totalSettings} paramètres");
            
            _logger.LogInformation("?? Seed terminé avec succès ! Plateformes: {Platforms}, Langues: {Languages}, Paramètres: {Settings}", 
                totalPlatforms, totalLanguages, totalSettings);

            return Ok(new
            {
                Success = true,
                Message = "Données de seed ajoutées avec succès",
                Data = result,
                Summary = new
                {
                    TotalPlatforms = totalPlatforms,
                    TotalLanguages = totalLanguages,
                    TotalSettings = totalSettings
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "? Erreur lors du seed des données");
            return BadRequest(new
            {
                Success = false,
                Message = "Erreur lors du seed des données",
                Error = ex.Message
            });
        }
    }

    /// <summary>
    /// Vérifie l'état des données de seed
    /// </summary>
    [HttpGet("status")]
    public async Task<IActionResult> GetSeedStatus()
    {
        try
        {
            var platformCount = await _context.Platforms.CountAsync();
            var languageCount = await _context.SupportedLanguages.CountAsync();
            var settingCount = await _context.GlobalSettings.CountAsync();

            var status = new
            {
                DatabaseExists = await _context.Database.CanConnectAsync(),
                Platforms = new
                {
                    Count = platformCount,
                    HasData = platformCount > 0,
                    Names = await _context.Platforms.Select(p => p.Name).ToListAsync()
                },
                Languages = new
                {
                    Count = languageCount,
                    HasData = languageCount > 0,
                    Codes = await _context.SupportedLanguages.Select(l => new { l.Code, l.Label }).ToListAsync()
                },
                Settings = new
                {
                    Count = settingCount,
                    HasData = settingCount > 0,
                    Keys = await _context.GlobalSettings.Select(s => s.Key).ToListAsync()
                },
                ReadyForUse = platformCount > 0 && languageCount > 0 && settingCount > 0
            };

            return Ok(status);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la vérification du statut");
            return BadRequest(new
            {
                Success = false,
                Message = "Erreur lors de la vérification du statut",
                Error = ex.Message
            });
        }
    }
}