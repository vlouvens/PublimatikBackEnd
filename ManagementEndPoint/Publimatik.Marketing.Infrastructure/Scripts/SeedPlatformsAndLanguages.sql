-- ========================================
-- Script d'insertion des données initiales
-- Platforms et SupportedLanguages
-- ========================================

-- Insertion des Platforms
INSERT INTO "Platforms" ("Id", "Name", "Description", "IsActive", "CreatedAt", "UpdatedAt") 
VALUES 
    ('10000000-0000-0000-0000-000000000001', 'Facebook', 'Réseau social Facebook pour partager du contenu avec vos amis et followers', true, '2024-01-01 00:00:00+00', '2024-01-01 00:00:00+00'),
    ('10000000-0000-0000-0000-000000000002', 'Twitter', 'Plateforme de microblogging Twitter (X) pour des messages courts et engageants', true, '2024-01-01 00:00:00+00', '2024-01-01 00:00:00+00'),
    ('10000000-0000-0000-0000-000000000003', 'LinkedIn', 'Réseau social professionnel LinkedIn pour le contenu business et corporate', true, '2024-01-01 00:00:00+00', '2024-01-01 00:00:00+00'),
    ('10000000-0000-0000-0000-000000000004', 'Instagram', 'Plateforme visuelle Instagram pour le partage de photos et stories', true, '2024-01-01 00:00:00+00', '2024-01-01 00:00:00+00'),
    ('10000000-0000-0000-0000-000000000005', 'TikTok', 'Plateforme de vidéos courtes TikTok pour du contenu viral et engageant', true, '2024-01-01 00:00:00+00', '2024-01-01 00:00:00+00'),
    ('10000000-0000-0000-0000-000000000006', 'YouTube', 'Plateforme vidéo YouTube pour du contenu long-format et des chaînes', true, '2024-01-01 00:00:00+00', '2024-01-01 00:00:00+00')
ON CONFLICT ("Id") DO NOTHING;

-- Insertion des SupportedLanguages
INSERT INTO "SupportedLanguages" ("Id", "Code", "Label", "NativeName", "IsActive", "IsDefault", "Direction", "DisplayOrder", "CreatedAt", "UpdatedAt") 
VALUES 
    ('20000000-0000-0000-0000-000000000001', 'fr', 'Français', 'Français', true, true, 'ltr', 1, '2024-01-01 00:00:00+00', '2024-01-01 00:00:00+00'),
    ('20000000-0000-0000-0000-000000000002', 'en', 'English', 'English', true, false, 'ltr', 2, '2024-01-01 00:00:00+00', '2024-01-01 00:00:00+00')
ON CONFLICT ("Code") DO NOTHING;

-- Insertion des GlobalSettings pour la configuration
INSERT INTO "GlobalSettings" ("Key", "Value", "Description", "Type", "CreatedAt", "UpdatedAt") 
VALUES 
    ('DefaultPlatforms', '["Facebook", "Twitter", "LinkedIn", "Instagram", "TikTok", "YouTube"]', 'Liste des plateformes par défaut supportées par l''application', 'JSON', '2024-01-01 00:00:00+00', '2024-01-01 00:00:00+00'),
    ('DefaultLanguage', 'fr', 'Code de la langue par défaut de l''application', 'String', '2024-01-01 00:00:00+00', '2024-01-01 00:00:00+00'),
    ('SupportedLanguages', '["fr", "en"]', 'Liste des codes de langues supportées par l''application', 'JSON', '2024-01-01 00:00:00+00', '2024-01-01 00:00:00+00'),
    ('TrialDefaultDuration', '7', 'Durée par défaut d''une période d''essai en jours', 'Int', '2024-01-01 00:00:00+00', '2024-01-01 00:00:00+00'),
    ('TrialAutoConversion', 'false', 'Indique si les essais doivent être automatiquement convertis en abonnements payants', 'Boolean', '2024-01-01 00:00:00+00', '2024-01-01 00:00:00+00')
ON CONFLICT ("Key") DO NOTHING;

-- Message de confirmation
SELECT 'Données initiales pour Platforms et SupportedLanguages insérées avec succès' AS "Message";