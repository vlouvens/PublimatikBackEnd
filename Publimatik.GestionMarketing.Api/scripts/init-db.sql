-- Publimatik Database Initialization Script
-- This script is automatically executed when PostgreSQL container starts

-- Create database if not exists
SELECT 'CREATE DATABASE publimatik'
WHERE NOT EXISTS (SELECT FROM pg_database WHERE datname = 'publimatik');

-- Connect to publimatik database
\c publimatik;

-- Create extensions if needed
CREATE EXTENSION IF NOT EXISTS "uuid-ossp";
CREATE EXTENSION IF NOT EXISTS "pg_stat_statements";

-- Create application user if not exists
DO $$
BEGIN
    IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'publimatik_app') THEN
        CREATE ROLE publimatik_app LOGIN PASSWORD 'publimatik_app_pass';
    END IF;
END
$$;

-- Grant permissions
GRANT ALL PRIVILEGES ON DATABASE publimatik TO publimatik;
GRANT ALL PRIVILEGES ON DATABASE publimatik TO publimatik_app;

-- Set timezone
SET timezone = 'UTC';

-- Create schema (optional, can be done by EF migrations)
DO $$
BEGIN
    -- Only execute if tables don't exist yet
    IF NOT EXISTS (SELECT FROM information_schema.tables WHERE table_name = 'Users') THEN
        -- Users table
        CREATE TABLE IF NOT EXISTS "Users" (
            "Id" UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
            "Name" VARCHAR(255) NOT NULL,
            "Email" VARCHAR(255) NOT NULL UNIQUE,
            "Company" VARCHAR(255) NULL,
            "PasswordHash" VARCHAR(255) NOT NULL,
            "RefreshToken" VARCHAR(1000) NULL,
            "RefreshTokenExpiryTime" TIMESTAMP NULL,
            "Role" VARCHAR(50) NOT NULL DEFAULT 'User',
            "IsDeleted" BOOLEAN NOT NULL DEFAULT FALSE,
            "DeletedAt" TIMESTAMP NULL,
            "IsTwoFactorEnabled" BOOLEAN NOT NULL DEFAULT FALSE,
            "TwoFactorSecretKey" VARCHAR(255) NULL,
            "LastLoginIp" VARCHAR(45) NULL,
            "LastLoginAt" TIMESTAMP NULL,
            "FailedLoginAttempts" INTEGER NOT NULL DEFAULT 0,
            "LockedUntil" TIMESTAMP NULL,
            "CreatedAt" TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
            "UpdatedAt" TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP
        );

        -- Posts table
        CREATE TABLE IF NOT EXISTS "Posts" (
            "Id" UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
            "UserId" UUID NOT NULL REFERENCES "Users"("Id") ON DELETE CASCADE,
            "Title" VARCHAR(500) NOT NULL,
            "Content" TEXT NOT NULL,
            "Tags" TEXT[] NULL,
            "ScheduledDate" TIMESTAMP NOT NULL,
            "Channel" VARCHAR(50) NOT NULL,
            "Status" VARCHAR(50) NOT NULL DEFAULT 'Draft',
            "ImageUrl" VARCHAR(1000) NULL,
            "IsPublished" BOOLEAN NOT NULL DEFAULT FALSE,
            "PublishedAt" TIMESTAMP NULL,
            "TargetPlatforms" TEXT[] NULL,
            "PublishingAttempts" INTEGER NOT NULL DEFAULT 0,
            "MaxRetryAttempts" INTEGER NOT NULL DEFAULT 3,
            "NextRetryAt" TIMESTAMP NULL,
            "PublishingError" TEXT NULL,
            "PlatformStatus" JSONB NULL,
            "CreatedAt" TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
            "UpdatedAt" TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP
        );

        -- Publishing Job Queue table
        CREATE TABLE IF NOT EXISTS "PublishingJobQueues" (
            "Id" UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
            "UserId" UUID NOT NULL REFERENCES "Users"("Id") ON DELETE CASCADE,
            "PostId" UUID NOT NULL REFERENCES "Posts"("Id") ON DELETE CASCADE,
            "Platform" VARCHAR(50) NOT NULL,
            "Title" VARCHAR(500) NOT NULL,
            "Content" TEXT NOT NULL,
            "ImageUrl" VARCHAR(1000) NULL,
            "ScheduledDate" TIMESTAMP NOT NULL,
            "ScheduledFor" TIMESTAMP NOT NULL,
            "Status" VARCHAR(50) NOT NULL DEFAULT 'Pending',
            "RetryCount" INTEGER NOT NULL DEFAULT 0,
            "MaxRetryAttempts" INTEGER NOT NULL DEFAULT 3,
            "NextRetryAt" TIMESTAMP NULL,
            "LastError" TEXT NULL,
            "ErrorMessage" TEXT NULL,
            "ProcessedAt" TIMESTAMP NULL,
            "CreatedAt" TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
            "UpdatedAt" TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP
        );

        -- Social Media Publish Log table
        CREATE TABLE IF NOT EXISTS "SocialMediaPublishLogs" (
            "Id" UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
            "UserId" UUID NOT NULL REFERENCES "Users"("Id") ON DELETE CASCADE,
            "PublishingJobId" UUID NOT NULL REFERENCES "PublishingJobQueues"("Id") ON DELETE CASCADE,
            "PostId" UUID NOT NULL REFERENCES "Posts"("Id") ON DELETE CASCADE,
            "Platform" VARCHAR(50) NOT NULL,
            "Status" VARCHAR(50) NOT NULL,
            "Action" VARCHAR(50) NOT NULL,
            "PostIdOnPlatform" VARCHAR(255) NULL,
            "Response" TEXT NULL,
            "ErrorMessage" TEXT NULL,
            "ImageUrl" VARCHAR(1000) NULL,
            "VideoUrl" VARCHAR(1000) NULL,
            "PublishedAt" TIMESTAMP NULL,
            "CreatedAt" TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP
        );

        -- Create indexes for performance
        CREATE INDEX "idx_posts_userid" ON "Posts"("UserId");
        CREATE INDEX "idx_posts_status" ON "Posts"("Status");
        CREATE INDEX "idx_publishingjobqueues_userid" ON "PublishingJobQueues"("UserId");
        CREATE INDEX "idx_publishingjobqueues_postid" ON "PublishingJobQueues"("PostId");
        CREATE INDEX "idx_publishingjobqueues_status" ON "PublishingJobQueues"("Status");
        CREATE INDEX "idx_publishingjobqueues_scheduledfor" ON "PublishingJobQueues"("ScheduledFor");
        CREATE INDEX "idx_socialmediapublishlogs_userid" ON "SocialMediaPublishLogs"("UserId");
        CREATE INDEX "idx_socialmediapublishlogs_publishingjobid" ON "SocialMediaPublishLogs"("PublishingJobId");
        CREATE INDEX "idx_socialmediapublishlogs_postid" ON "SocialMediaPublishLogs"("PostId");
        CREATE INDEX "idx_socialmediapublishlogs_platform" ON "SocialMediaPublishLogs"("Platform");
        CREATE INDEX "idx_socialmediapublishlogs_status" ON "SocialMediaPublishLogs"("Status");
    END IF;
END
$$;

-- Create sample data for development (optional)
-- This will be handled by Entity Framework Code First migrations or can be added here

COMMENT ON DATABASE publimatik IS 'Publimatik Marketing SaaS Database';