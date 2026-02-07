-- ========================================
-- Script de mise à jour pour la table Trials
-- Configuration complète selon les spécifications
-- ========================================

-- Vérifier si la table Trials existe, sinon la créer
DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'Trials') THEN
        CREATE TABLE "Trials" (
            "Id" uuid PRIMARY KEY DEFAULT gen_random_uuid(),
            "UserId" uuid NOT NULL,
            "PlanId" uuid NOT NULL,
            "StartDate" timestamp with time zone NOT NULL,
            "EndDate" timestamp with time zone NOT NULL,
            "Status" varchar(20) NOT NULL DEFAULT 'Active',
            "DurationDays" integer NOT NULL DEFAULT 7,
            "ConvertedAt" timestamp with time zone NULL,
            "CancellationReason" varchar(500) NULL,
            "CreatedAt" timestamp with time zone NOT NULL DEFAULT now(),
            "UpdatedAt" timestamp with time zone NULL
        );
        
        -- Index pour optimiser les performances
        CREATE INDEX "IX_Trials_UserId" ON "Trials" ("UserId");
        CREATE INDEX "IX_Trials_PlanId" ON "Trials" ("PlanId");
        CREATE INDEX "IX_Trials_Status" ON "Trials" ("Status");
        CREATE INDEX "IX_Trials_StartDate" ON "Trials" ("StartDate");
        CREATE INDEX "IX_Trials_EndDate" ON "Trials" ("EndDate");
        CREATE INDEX "IX_Trials_UserId_Status" ON "Trials" ("UserId", "Status");
        CREATE INDEX "IX_Trials_Status_EndDate" ON "Trials" ("Status", "EndDate");
        
        -- Contraintes de clés étrangères (ajustez selon vos noms de tables)
        -- ALTER TABLE "Trials" ADD CONSTRAINT "FK_Trials_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE;
        -- ALTER TABLE "Trials" ADD CONSTRAINT "FK_Trials_SubscriptionPlans_PlanId" FOREIGN KEY ("PlanId") REFERENCES "SubscriptionPlans" ("Id") ON DELETE RESTRICT;
        
        RAISE NOTICE 'Table Trials créée avec succès';
    ELSE
        RAISE NOTICE 'Table Trials existe déjà';
    END IF;
END
$$;

-- Vérifier les colonnes et les ajouter si nécessaire
DO $$
BEGIN
    -- Vérifier Status
    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name = 'Trials' AND column_name = 'Status') THEN
        ALTER TABLE "Trials" ADD COLUMN "Status" varchar(20) NOT NULL DEFAULT 'Active';
    END IF;
    
    -- Vérifier DurationDays
    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name = 'Trials' AND column_name = 'DurationDays') THEN
        ALTER TABLE "Trials" ADD COLUMN "DurationDays" integer NOT NULL DEFAULT 7;
    END IF;
    
    -- Vérifier ConvertedAt
    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name = 'Trials' AND column_name = 'ConvertedAt') THEN
        ALTER TABLE "Trials" ADD COLUMN "ConvertedAt" timestamp with time zone NULL;
    END IF;
    
    -- Vérifier CancellationReason
    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name = 'Trials' AND column_name = 'CancellationReason') THEN
        ALTER TABLE "Trials" ADD COLUMN "CancellationReason" varchar(500) NULL;
    END IF;
    
    -- Vérifier UpdatedAt
    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name = 'Trials' AND column_name = 'UpdatedAt') THEN
        ALTER TABLE "Trials" ADD COLUMN "UpdatedAt" timestamp with time zone NULL;
    END IF;
END
$$;

-- Message de confirmation
SELECT 'Configuration de la table Trials terminée avec succès' AS "Message";