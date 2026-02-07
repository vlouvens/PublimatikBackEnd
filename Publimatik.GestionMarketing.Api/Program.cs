using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;
using Serilog;
using Serilog.Events;
using Serilog.Sinks.SystemConsole.Themes;
using Serilog.Sinks.Grafana.Loki;
using Publimatik.Marketing.Infrastructure.Data;
using Publimatik.Marketing.Application.DependencyInjection;
using Publimatik.Marketing.Infrastructure.DependencyInjection;
using Publimatik.GestionMarketing.Api.Middleware;
using Publimatik.GestionMarketing.Api.Services;
using Publimatik.GestionMarketing.Api.Extensions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.HttpOverrides;
using Prometheus;
using Stripe;
using Publimatik.Marketing.Application.Extensions;

// Configuration Serilog au démarrage avec intégration Loki
var lokiUrl = Environment.GetEnvironmentVariable("LOKI_URL") ?? "http://localhost:3100";
var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Development";
var serviceName = "publimatik-api";
var serviceVersion = "3.2.0";

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Debug()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Information)
    .MinimumLevel.Override("Microsoft.Hosting.Lifetime", LogEventLevel.Information)
    .MinimumLevel.Override("System", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Application", serviceName)
    .Enrich.WithProperty("Version", serviceVersion)
    .Enrich.WithProperty("Environment", environment)
    .Enrich.WithProperty("MachineName", Environment.MachineName)
    .WriteTo.Console(
        theme: AnsiConsoleTheme.Code,
        outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}")
    .WriteTo.File(
        path: "logs/publimatik-.txt",
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 7,
        restrictedToMinimumLevel: LogEventLevel.Information,
        outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}")
    .WriteTo.GrafanaLoki(
        uri: lokiUrl,
        labels: new List<LokiLabel>
        {
            new() { Key = "app", Value = serviceName },
            new() { Key = "env", Value = environment.ToLowerInvariant() },
            new() { Key = "version", Value = serviceVersion },
            new() { Key = "instance", Value = Environment.MachineName.ToLowerInvariant() }
        },
        restrictedToMinimumLevel: LogEventLevel.Information,
        batchPostingLimit: 1000,
        period: TimeSpan.FromSeconds(2)
    )
    .CreateLogger();

// (Déplacé en bas du fichier pour respecter les règles des top-level statements)

try
{
    Log.Information("🚀 Démarrage de Publimatik API v3.1 - Intégration Stripe Complète");

    var builder = WebApplication.CreateBuilder(args);

    // === CONFIGURATION DES VARIABLES D'ENVIRONNEMENT ===
    builder.ConfigureEnvironmentVariables();

    // Utiliser Serilog comme provider de logging
    builder.Host.UseSerilog();

    // === VALIDATION DES VARIABLES D'ENVIRONNEMENT ===
    if (!builder.Configuration.ValidateRequiredEnvironmentVariables())
    {
        Log.Fatal("❌ Des variables d'environnement requises sont manquantes. L'application ne peut pas démarrer.");
        return;
    }

    // === CONFIGURATION STRIPE ===
    var stripeSecretKey = builder.Configuration["Stripe:SecretKey"];
    if (!string.IsNullOrEmpty(stripeSecretKey))
    {
        StripeConfiguration.ApiKey = stripeSecretKey;
        Log.Information("✅ Stripe configuré avec succès");
    }
    else
    {
        Log.Warning("⚠️ Clé secrète Stripe non configurée - fonctionnalités de paiement désactivées");
    }

    // === CONFIGURATION DE BASE ===
    builder.Services.AddControllers(options =>
    {
        // Configuration pour les réponses API
        options.Filters.Add(new ProducesAttribute("application/json"));
    });

    // Configuration pour les forwarded headers (important pour la production)
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    });

    // === SWAGGER (OpenAPI) ===
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(c =>
    {
       c.SwaggerDoc("v1", new OpenApiInfo
        {
            Version = "v3.1",
            Title = "Publimatik API - Stripe Integration Complete",
            Description = """
                API complète de Publimatik v3.1 avec intégration Stripe complète.
                
                ## 🌟 Nouveautés v3.1
                - 💳 **Intégration Stripe complète** : Abonnements, essais gratuits, webhooks
                - 🔄 **Changement de plans** : Upgrade/downgrade avec proratisation
                - 📅 **Fréquence de facturation** : Mensuel ↔ Annuel avec gestion au prorata
                - 🆓 **Essais gratuits** : 14 jours avec extensions et conversions
                - 📧 **Notifications avancées** : Email pour tous les événements d'abonnement
                - 🔗 **Webhooks Stripe** : Traitement automatique de tous les événements
                - 📊 **Métriques d'usage** : Suivi des limites par fonctionnalité
                - 🎫 **Codes promo** : Support des réductions et promotions
                
                ## 🌍 Fonctionnalités Existantes
                - 🌍 **Système multilangue** : Support complet i18n avec fallback automatique
                - 📰 **Blog multilingue** : Articles avec catégories, tags, commentaires et SEO
                - 📞 **Contact avancé** : Formulaire, notifications admin et anti-spam
                - 👥 **Gestion utilisateurs** : Profils étendus avec préférences locales
                - 🏢 **Multi-entreprises** : Gestion d'organisations avec préférences
                - 🔐 **Rôles granulaires** : Permissions par module et fonctionnalité
                - 📊 **Analytics avancées** : Métriques par langue et région
                
                ## 💳 Plans d'abonnement
                - **Gratuit** : 5 posts/mois, 1 compte social
                - **Basique** : 50 posts/mois, 3 comptes sociaux, analytics de base
                - **Pro** : 200 posts/mois, 10 comptes sociaux, analytics avancées
                - **Entreprise** : Illimité avec support dédié
                
                ## 🔑 Authentification
                Utilisez Bearer Token dans l'header Authorization.
                
                ## 🌍 Multilingue
                Paramètre `locale` accepté : fr, en, es, de
                """,
            Contact = new OpenApiContact
            {
                Name = "Équipe Publimatik",
                Email = "contact@publimatik.com",
                Url = new Uri("https://publimatik.com")
            },
            License = new OpenApiLicense
            {
                Name = "MIT License",
                Url = new Uri("https://opensource.org/licenses/MIT")
            }

            
        });

        // Configuration pour l'authentification JWT dans Swagger
        c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "Bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Entrez votre token JWT au format: Bearer {votre_token}"
        });

        c.AddSecurityRequirement(new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference
                    {
                        Type = ReferenceType.SecurityScheme,
                        Id = "Bearer"
                    }
                },
                Array.Empty<string>()
            }
        });
        // Utiliser le nom complet du type pour éviter les conflits de schéma
        c.CustomSchemaIds(type => type.FullName);
        // Optionnel : inclure les XML comments si disponibles
        var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
        var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
        if (System.IO.File.Exists(xmlPath))
            c.IncludeXmlComments(xmlPath);
    });

    // === BASE DE DONNÉES ===
    // Configuration SQLite pour le développement
    var dbType = Environment.GetEnvironmentVariable("DB_TYPE") ?? "sqlite";
    var connectionString = Environment.GetEnvironmentVariable("DB_CONNECTION_STRING") 
        ?? "Data Source=/app/data/publimatik_dev.db";

    Log.Information("🗃️ Configuration base de données : {DbType} (développement)", dbType);
    Log.Information("🔗 Connexion : {ConnectionString}", connectionString.Replace("Password=", "Password=***"));

    // Validation pour base de données SQLite
    if (dbType.ToLower() == "sqlite")
    {
        var dbPath = connectionString.Replace("Data Source=", "");
        var dbDirectory = Path.GetDirectoryName(dbPath);
        if (!string.IsNullOrEmpty(dbDirectory) && !Directory.Exists(dbDirectory))
        {
            Directory.CreateDirectory(dbDirectory);
            Log.Information("� Répertoire de base de données créé : {Directory}", dbDirectory);
        }
    }

    Log.Information("✅ Toutes les variables d'environnement requises sont présentes");


    // conteneur DI Application\
    builder.Services
        .AddApplicationServices();
    builder.Services .AddSubscriptionServices(builder.Configuration);
    builder.Services
        .AddCompleteAuthenticationStack();

    // Infrastructure de base avec SQLite
    builder.Services.AddDbContext<PublimatikDbContext>(options =>
        options.UseSqlite(connectionString));
    
    try
    {
        builder.Services
            .AddInfrastructureServices(builder.Configuration);
    }
    catch
    {
        Log.Warning("Infrastructure avancée non disponible, utilisation du contexte de base");
    }

    // === SERVICES API SÉCURISÉS === ✅ Utilisation de notre classe
    try
    {
        builder.Services.AddSecureApiServices(builder.Configuration);
    }
    catch
    {
        // En cas d'erreur, continuer sans services sécurisés avancés
        builder.Services.AddAuthentication();
        builder.Services.AddAuthorization();
    }

    // === SERVICES STRIPE ET ABONNEMENTS ===
    builder.Services.AddSingleton<SubscriptionEmailService>();
    builder.Services.AddSingleton<IStripeWebhookMetricsService, StripeWebhookMetricsService>();
    builder.Services.AddScoped<StripeWebhookHelper>();
    builder.Services.AddHostedService<StripeSubscriptionBackgroundService>();

    // === AUTHENTIFICATION JWT ===
    // Supporte les deux styles de section: "JWT" (code existant) ou "Jwt" (dans appsettings.json actuel)
    var jwtSection = builder.Configuration.GetSection("JWT");
    if (!jwtSection.Exists() || string.IsNullOrWhiteSpace(jwtSection["SecretKey"]))
    {
        // Fallback vers "Jwt"
        var alt = builder.Configuration.GetSection("Jwt");
        if (alt.Exists()) jwtSection = alt;
    }

    var jwtKey = jwtSection["SecretKey"]
        ?? throw new InvalidOperationException("JWT SecretKey not configured (sections 'JWT' ou 'Jwt')");
    var jwtIssuer = jwtSection["Issuer"] ?? "PublimatikAPI";
    var jwtAudience = jwtSection["Audience"] ?? "PublimatikClient";
    // Accepte soit ExpireHours soit ExpirationMinutes
    int jwtExpireHours = 24;
    if (int.TryParse(jwtSection["ExpireHours"], out var eh) && eh > 0)
        jwtExpireHours = eh;
    else if (int.TryParse(jwtSection["ExpirationMinutes"], out var em) && em > 0)
        jwtExpireHours = (int)Math.Ceiling(em / 60.0);

    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
            options.SaveToken = true;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
                ValidateIssuer = true,
                ValidIssuer = jwtIssuer,
                ValidateAudience = true,
                ValidAudience = jwtAudience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromMinutes(5)
            };

            options.Events = new JwtBearerEvents
            {
                OnMessageReceived = context =>
                {
                    // 🍪 Lire le token JWT depuis les cookies HTTPOnly
                    var accessToken = context.Request.Cookies["access_token"] 
                                    ?? context.Request.Cookies["__Host-access_token"];
                    
                    if (!string.IsNullOrEmpty(accessToken))
                    {
                        context.Token = accessToken;
                        Log.Debug("Token JWT lu depuis cookie pour authentification");
                    }
                    else
                    {
                        Log.Debug("Aucun token JWT trouvé dans les cookies");
                    }
                    
                    return Task.CompletedTask;
                },
                OnAuthenticationFailed = context =>
                {
                    Log.Warning("Échec d'authentification JWT: {Error}", context.Exception.Message);
                    return Task.CompletedTask;
                },
                OnTokenValidated = context =>
                {
                    Log.Information("Token JWT validé pour l'utilisateur: {User}", 
                        context.Principal?.Identity?.Name ?? "Unknown");
                    return Task.CompletedTask;
                }
            };
        });

    // === AUTORISATION ===
    builder.Services.AddAuthorization(options =>
    {
        // Politique par défaut
        options.DefaultPolicy = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .Build();

        // Politiques spécifiques
        options.AddPolicy("AdminOnly", policy => 
            policy.RequireRole("admin", "superadmin"));
        
        options.AddPolicy("SuperAdminOnly", policy => 
            policy.RequireRole("superadmin"));

        options.AddPolicy("ContentEditor", policy => 
            policy.RequireRole("admin", "superadmin", "editor"));

        options.AddPolicy("ContactManager", policy => 
            policy.RequireRole("admin", "superadmin", "support"));

        options.AddPolicy("MultilingualAdmin", policy => 
            policy.RequireRole("admin", "superadmin"));
    });

    // === CORS ===
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("PublimatikCors", policy =>
        {
            if (builder.Environment.IsDevelopment() || builder.Environment.EnvironmentName == "Docker")
            {
                policy
                    .WithOrigins(
                        "http://localhost:3000",
                        "http://localhost:3001",
                        "http://localhost:5080",
                        "http://localhost:5000",
                        "http://localhost:8080"
                    )
                    .AllowAnyMethod()
                    .AllowAnyHeader()
                    .AllowCredentials();
            }
            else
            {
                // Configuration plus restrictive pour la production
                var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() 
                    ?? new[] { "https://publimatik.com", "https://www.publimatik.com" };

                policy
                    .WithOrigins(allowedOrigins)
                    .AllowAnyMethod()
                    .AllowAnyHeader()
                    .AllowCredentials();
            }
        });
    });
    // === CACHE ET SESSION ===
    builder.Services.AddMemoryCache();
    
    // Configuration du cache distribué avec fallback sécurisé
    var redisConnection = builder.Configuration.GetConnectionString("Redis");
    if (!string.IsNullOrEmpty(redisConnection) && redisConnection != "localhost:6379")
    {
        try
        {
            builder.Services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = redisConnection;
                options.InstanceName = "PublimatikCache";
            });
        }
        catch
        {
            // Fallback vers cache mémoire distribué si Redis échoue
            builder.Services.AddDistributedMemoryCache();
        }
    }
    else
    {
        // Utiliser cache mémoire distribué comme fallback par défaut
        builder.Services.AddDistributedMemoryCache();
    }
    
    builder.Services.AddSession(options =>
    {
        options.IdleTimeout = TimeSpan.FromMinutes(30);
        options.Cookie.HttpOnly = true;
        options.Cookie.IsEssential = true;
        options.Cookie.Name = "PublimatikSession";
    });

    // === MÉTRIQUES PROMETHEUS (Configuration simplifiée) ===
    // Pas besoin d'enregistrer MetricServer, Prometheus.AspNetCore le gère automatiquement

    // === CONFIGURATION DES HEALTH CHECKS ===
    builder.Services.AddHealthChecks()
        .AddNpgSql(connectionString, name: "postgresql")
        .AddCheck("stripe", () =>
        {
            try
            {
                // Test simple de connectivité Stripe
                var balanceService = new BalanceService();
                var balance = balanceService.Get();
                return Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Healthy("Stripe API accessible");
            }
            catch (Exception ex)
            {
                return Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Degraded($"Stripe API error: {ex.Message}");
            }
        }, tags: new[] { "stripe", "payments" })
        .AddCheck("self", () => Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Healthy());

    var app = builder.Build();


    // === MIDDLEWARE PIPELINE ===

    // Forwarded Headers (doit être en premier)
    app.UseForwardedHeaders();

    // CORS (DOIT être avant UseRouting et autres middlewares pour les requêtes preflight OPTIONS)
    app.UseCors("PublimatikCors");

    // Middleware de sécurité (APRÈS CORS pour ne pas interférer avec preflight)
    app.UseSecurityMiddleware();

    // Métriques Prometheus (avant tout middleware de routage)
    app.UseRouting();
    app.UseHttpMetrics(); // Middleware pour les métriques HTTP

    // CSRF double-submit (après CORS pour avoir les headers, avant auth)
    app.UseMiddleware<Publimatik.GestionMarketing.Api.Security.CsrfProtectionMiddleware>();

    // Session (nécessaire pour le tracking des vues d'articles)
    app.UseSession();

    // === MIDDLEWARES STRIPE (avant authentification pour les webhooks) ===
    // Rendre l'enregistrement des webhooks conditionnel pour plus de robustesse
    var stripeWebhookSecret = app.Configuration["Stripe:WebhookSecret"];
    if (!string.IsNullOrEmpty(stripeWebhookSecret))
    {
        app.UseStripeWebhooks();
        Log.Information("✅ Webhooks Stripe configurés et activés.");
    }
    else
    {
        Log.Warning("⚠️ Secret de webhook Stripe non configuré. Le endpoint des webhooks est désactivé. C'est normal pour les tests, mais requis en production.");
    }

    // Configuration pour développement et Docker
    if (app.Environment.IsDevelopment() || app.Environment.EnvironmentName == "Docker")
    {
        app.UseSwagger();
        app.UseSwaggerUI(c =>
        {
            c.SwaggerEndpoint("/swagger/v1/swagger.json", "Publimatik API v3.1");
            c.DocumentTitle = "Publimatik API - Documentation Stripe";
            c.DefaultModelsExpandDepth(-1); // Ne pas expand les modèles par défaut
            c.DisplayRequestDuration();
            c.EnableFilter();
            c.EnableDeepLinking();
            c.RoutePrefix = "swagger";
        });

        Log.Information("🔧 Mode développement activé - Swagger disponible sur /swagger");
    }
    else
    {
        // Middleware de gestion d'erreurs pour la production
        app.UseExceptionHandler("/Error");
        app.UseHsts();
        app.UseHttpsRedirection();
    }

    // Authentification et autorisation
    app.UseAuthentication();
    app.UseAuthorization();

    // Middleware personnalisés
    app.UseMiddleware<AdvancedExceptionHandlingMiddleware>();
    
    // Feature access middleware pour contrôler l'accès aux fonctionnalités
    app.UseMiddleware<FeatureAccessMiddleware>();

    // === ENDPOINTS ===

    // Health checks
    app.MapHealthChecks("/health", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
    {
        ResponseWriter = async (context, report) =>
        {
            context.Response.ContentType = "application/json";
            var response = new
            {
                status = report.Status.ToString(),
                timestamp = DateTime.UtcNow,
                checks = report.Entries.Select(x => new
                {
                    name = x.Key,
                    status = x.Value.Status.ToString(),
                    duration = x.Value.Duration.TotalMilliseconds,
                    description = x.Value.Description,
                    tags = x.Value.Tags
                })
            };
            await context.Response.WriteAsync(System.Text.Json.JsonSerializer.Serialize(response));
        }
    });

    // Métriques Prometheus
    app.MapMetrics();

    // Endpoint spécialisé pour les métriques Stripe
    app.MapGet("/metrics/stripe", () =>
    {
        var metrics = new
        {
            timestamp = DateTime.UtcNow,
            stripe_status = !string.IsNullOrEmpty(stripeSecretKey) ? "enabled" : "disabled",
            webhook_endpoint = "/api/subscriptions/webhook",
            plans_configured = app.Configuration.GetSection("Stripe:Plans").GetChildren().Count(),
            features = new[]
            {
                "subscription_management",
                "plan_changes",
                "billing_frequency_changes",
                "trial_management",
                "webhook_processing",
                "proration_calculations",
                "promotion_codes"
            }
        };
        return Results.Json(metrics);
    }).WithTags("Metrics").AllowAnonymous();

    // API Controllers
    app.MapControllers();

    // Endpoint racine avec informations API
    app.MapGet("/", () => new
    {
        name = "Publimatik API",
        version = "3.1.0",
        description = "API Marketing SaaS avec intégration Stripe complète",
        features = new[]
        {
            "🌍 Système multilangue (fr, en, es, de)",
            "📰 Blog multilingue avec SEO",
            "📞 Contact avancé avec anti-spam",
            "👥 Gestion utilisateurs étendue",
            "🏢 Support multi-entreprises",
            "🔐 Authentification JWT sécurisée",
            "📊 Analytics temps réel",
            "🎯 Publication multi-plateformes",
            "💾 Upload de médias optimisé",
            "🔔 Notifications temps réel",
            "💳 Intégration Stripe complète",
            "🆓 Essais gratuits avec extensions",
            "🔄 Changement de plans dynamique",
            "📧 Notifications email automatiques",
            "🎫 Support des codes promo"
        },
        plans = new
        {
            free = new { posts_per_month = 5, social_accounts = 1 },
            basic = new { posts_per_month = 50, social_accounts = 3, price = "9.90€/mois" },
            pro = new { posts_per_month = 200, social_accounts = 10, price = "29.90€/mois" },
            enterprise = new { posts_per_month = -1, social_accounts = -1, price = "99.90€/mois" }
        },
        stripe = new
        {
            enabled = !string.IsNullOrEmpty(stripeSecretKey),
            webhook_endpoint = "/api/subscriptions/webhook",
            supported_currencies = new[] { "US", "USD" },
            payment_methods = new[] { "card", "sepa_debit" }
        },
        documentation = "/swagger",
        health = "/health",
        metrics = "/metrics",
        stripe_metrics = "/metrics/stripe",
        timestamp = DateTime.UtcNow
    }).WithTags("API Info").AllowAnonymous();

    // === INITIALISATION BASE DE DONNÉES ===
    try
    {
        using var scope = app.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<PublimatikDbContext>();
        
        Log.Information("🔄 Vérification de la connectivité à la base de données...");
        
        if (await context.Database.CanConnectAsync())
        {
            Log.Information("✅ Connexion à la base de données établie");
            
            // Appliquer les migrations automatiquement en développement
            if (app.Environment.IsDevelopment())
            {
                var pendingMigrations = await context.Database.GetPendingMigrationsAsync();
                if (pendingMigrations.Any())
                {
                    Log.Information("⚡ Application de {Count} migrations en attente...", pendingMigrations.Count());
                    await context.Database.MigrateAsync();
                    Log.Information("✅ Migrations appliquées avec succès");
                }
            }
        }
        else
        {
            Log.Error("❌ Impossible de se connecter à la base de données");
        }
    }
    catch (Exception ex)
    {
        if (ex.Message.Contains("28P01") || ex.Message.Contains("password authentication") || 
            ex.Message.Contains("authentification par mot de passe"))
        {
            Log.Error(ex, "❌ Erreur d'authentification PostgreSQL. Veuillez utiliser fix-postgresql-auth-final.ps1");
        }
        else
        {
            Log.Error(ex, "❌ Erreur lors de l'initialisation de la base de données");
        }
        
        if (!app.Environment.IsDevelopment())
        {
            throw; // En production, arrêter l'application si la DB n'est pas accessible
        }
    }

    // === VÉRIFICATION STRIPE ===
    try
    {
        if (!string.IsNullOrEmpty(stripeSecretKey))
        {
            var stripeBalance = new BalanceService().Get();
            Log.Information("💳 Stripe connecté avec succès - Balance: {Available} disponible", 
                string.Join(", ", stripeBalance.Available.Select(b => $"{b.Amount/100m} {b.Currency.ToUpper()}")));

            // Vérifier la configuration des webhooks
            var webhookSecret = app.Configuration["Stripe:WebhookSecret"];
            if (!string.IsNullOrEmpty(webhookSecret))
            {
                Log.Information("🔗 Webhooks Stripe configurés - Endpoint: /api/subscriptions/webhook");
            }
            else
            {
                Log.Warning("⚠️ Secret de webhook Stripe non configuré - webhooks désactivés");
            }
        }
    }
    catch (Exception ex)
    {
        Log.Warning(ex, "⚠️ Problème de connectivité Stripe - les paiements peuvent ne pas fonctionner");
    }

    // === DÉMARRAGE DE L'APPLICATION ===
    var port = builder.Configuration.GetValue<int>("PORT", 5000);
    var originalPort = port;
    // Détection inline d'un port libre (évite fonction locale non résolue)
    for (int p = port; p < port + 50; p++)
    {
        try
        {
            bool free = true;
            var loopListener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, p);
            loopListener.Start();
            loopListener.Stop();
            try
            {
                var anyListener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Any, p);
                anyListener.Start();
                anyListener.Stop();
            }
            catch { free = false; }
            if (free)
            {
                port = p;
                break;
            }
        }
        catch { /* occupé: on tente le suivant */ }
    }
    if (port != originalPort)
        Log.Warning("⚠️ Port {OriginalPort} occupé. Utilisation du port alternatif {NewPort}", originalPort, port);

    // Forcer les URLs explicites (même en dev) pour éviter collision sur 5000
    app.Urls.Clear();
    
    // En mode Docker ou production, écouter sur toutes les interfaces
    var isInDocker = Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") == "true" ||
                     Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") == "Docker" ||
                     System.IO.File.Exists("/.dockerenv");
    
    if (app.Environment.IsDevelopment() && !isInDocker)
    {
        app.Urls.Add($"http://localhost:{port}");
    }
    else
    {
        app.Urls.Add($"http://*:{port}");
    }
    
    // Fix URL configuration - remove path base configuration
    if (app.Environment.IsDevelopment())
    {
        Log.Information("🌍 Publimatik API v3.1 démarrée (dev)");
        Log.Information("🔗 URL d'écoute: http://localhost:{Port}", port);
        Log.Information("💳 Intégration Stripe: {Status}", !string.IsNullOrEmpty(stripeSecretKey) ? "✅ Activée" : "❌ Désactivée");
        Log.Information("🔗 Webhooks Stripe: {Status}", !string.IsNullOrEmpty(app.Configuration["Stripe:WebhookSecret"]) ? "✅ Configurés" : "❌ Non configurés");
        Log.Information("🚀 L'API est prête à recevoir des requêtes avec paiements Stripe!");
    }
    else
    {
        Log.Information("🌍 Publimatik API v3.1 démarrée en production");
        Log.Information("🔗 Port d'écoute: {Port}", port);
    }

    // === APPLIQUER LES MIGRATIONS EF AUTOMATIQUEMENT ===
    try
    {
        using (var scope = app.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<PublimatikDbContext>();
            Log.Information("🔄 Vérification de la base de données et application des migrations...");
            await dbContext.Database.MigrateAsync();
            Log.Information("✅ Migrations appliquées avec succès");
        }
    }
    catch (Exception ex)
    {
        Log.Error(ex, "❌ Erreur lors de l'application des migrations");
    }

    await app.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "💥 Erreur fatale lors du démarrage de l'application");
    throw;
}
finally
{
    Log.Information("🛑 Arrêt de Publimatik API");
    Log.CloseAndFlush();
}

// === MÉTHODES UTILITAIRES ===

static string GetControllerTag(string? controllerName)
{
    return controllerName switch
    {
        "I18n" => "🌍 Multilingual - I18n",
        "SupportedLanguages" => "🌍 Multilingual - Languages", 
        "Contact" => "📞 Contact System",
        "Article" => "📰 Blog - Articles",
        "ArticleCategoryTag" => "📰 Blog - Categories & Tags",
        "UserProfile" => "👥 Users - Profiles",
        "Company" => "🏢 Companies",
        "Auth" => "🔐 Authentication",
        "Post" => "📝 Posts",
        "SuperAdmin" => "👑 Super Admin",
        "User" => "👤 Users",
        "Subscription" => "💳 Subscriptions & Billing",
        "Ideas" => "💡 Content Ideas",
        "SocialMedia" => "📱 Social Media",
        "Calendar" => "📅 Calendar",
        "Media" => "🖼️ Media Upload",
        "Features" => "⚙️ Features",
        "Templates" => "📄 Templates",
        _ => controllerName ?? "🔧 General"
    };
}

// Masquer les informations sensibles dans une chaîne de connexion
static string MaskConnectionString(string connectionString)
{
    if (string.IsNullOrEmpty(connectionString))
        return "[empty]";
        
    // Masquer les mots de passe
    var masked = System.Text.RegularExpressions.Regex.Replace(
        connectionString, 
        @"Password=([^;]*)", 
        "Password=***");
        
    return masked;
}

// Mettre à jour la chaîne de connexion dans le fichier de configuration
static void UpdateConnectionStringInConfig(string newConnectionString)
{
    try
    {
        var appsettingsPath = "appsettings.json";
        if (!System.IO.File.Exists(appsettingsPath))
            return;
        
        // Créer une sauvegarde
        var backupPath = $"{appsettingsPath}.bak.{DateTime.Now:yyyyMMddHHmmss}";
        System.IO.File.Copy(appsettingsPath, backupPath);
        
    

        // Lire le contenu JSON
        string jsonContent = System.IO.File.ReadAllText(appsettingsPath);
        
        // Convertir en objet dynamique pour modification
        var jsonDict = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(jsonContent);
        
        if (jsonDict != null && jsonDict.ContainsKey("ConnectionStrings"))
        {
            var connStrings = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(
                jsonDict["ConnectionStrings"].ToString() ?? "{}");
                
            if (connStrings != null)
            {
                connStrings["DefaultConnection"] = newConnectionString;
                jsonDict["ConnectionStrings"] = connStrings;
                
                // Sauvegarder le fichier modifié
                var options = new System.Text.Json.JsonSerializerOptions { WriteIndented = true };
                string newJson = System.Text.Json.JsonSerializer.Serialize(jsonDict, options);
                System.IO.File.WriteAllText(appsettingsPath, newJson);
                
                Log.Information("✅ Chaîne de connexion mise à jour dans appsettings.json");
            }
        }
    }
    catch (Exception ex)
    {
        Log.Warning(ex, "⚠️ Impossible de mettre à jour la chaîne de connexion dans le fichier de configuration");
    }
}

// Note: La méthode GetSimplifiedTypeName a été déplacée avant son utilisation dans c.CustomSchemaIds


// Déclaration partial requise pour tests / WebApplicationFactory
public partial class Program { }

