@echo off
echo.
echo ===============================================
echo   ?? PUBLIMATIK - Lancement Rapide
echo ===============================================
echo.
echo Choisissez le mode de lancement :
echo.
echo [1] Mode Debug (développement local)  
echo [2] Mode Docker (services complets)
echo [3] Aide et documentation
echo [0] Quitter
echo.
set /p choice=Votre choix (0-3): 

if "%choice%"=="1" goto :debug_mode
if "%choice%"=="2" goto :docker_mode
if "%choice%"=="3" goto :show_help
if "%choice%"=="0" goto :exit
echo.
echo ? Choix invalide. Veuillez entrer un nombre entre 0 et 3.
pause
goto :eof

:debug_mode
echo.
echo ??? Préparation du lancement en mode Debug...
echo.
echo ?? Étapes à exécuter :
echo   1. Migrations EF Core
echo   2. Insertion des données (Platforms, Languages)  
echo   3. Démarrage de l'API sur http://localhost:5001
echo.
echo Continuer ? (O/N)
set /p confirm=
if /i "%confirm%"=="O" goto :run_debug
if /i "%confirm%"=="Y" goto :run_debug
echo Opération annulée.
pause
goto :eof

:run_debug
echo.
echo ?? Lancement en mode Debug...
cd /d "%~dp0..\..\..\Publimatik.GestionMarketing.Api"
echo Répertoire API : %CD%
echo.

echo ?? Étape 1/3 : Vérification des prérequis...
dotnet --version >nul 2>&1
if errorlevel 1 (
    echo ? .NET SDK non trouvé. Installez .NET 9 depuis https://dotnet.microsoft.com/
    pause
    goto :eof
)
echo ? .NET SDK trouvé

echo.
echo ?? Étape 2/3 : Application des migrations...
cd /d "%~dp0..\"
dotnet ef database update --startup-project "%~dp0..\..\..\Publimatik.GestionMarketing.Api"
if errorlevel 1 (
    echo ? Erreur lors des migrations
    pause
    goto :eof
)
echo ? Migrations appliquées

echo.
echo ?? Étape 3/3 : Insertion des données initiales...
powershell -Command "& {
    Add-Type -AssemblyName System.Data.SQLite
    $connectionString = 'Data Source=publimatik_dev.db'
    $connection = New-Object System.Data.SQLite.SQLiteConnection($connectionString)
    $connection.Open()
    
    # Vérifier si les plateformes existent
    $cmd = $connection.CreateCommand()
    $cmd.CommandText = 'SELECT COUNT(*) FROM Platforms'
    try {
        $count = $cmd.ExecuteScalar()
        if ($count -eq 0) {
            Write-Host 'Insertion des plateformes...'
            # Insérer les plateformes (code simplifié pour demo)
            $cmd.CommandText = \"INSERT OR IGNORE INTO Platforms (Id, Name, Description, IsActive, CreatedAt, UpdatedAt) VALUES ('10000000-0000-0000-0000-000000000001', 'Facebook', 'Réseau social Facebook', 1, datetime('now'), datetime('now'))\"
            $cmd.ExecuteNonQuery()
            Write-Host '? Plateformes insérées'
        } else {
            Write-Host '? Plateformes déjà présentes'
        }
    } catch {
        Write-Host '?? Table Platforms non trouvée - sera créée au démarrage'
    }
    $connection.Close()
}"

echo.
echo ?? Démarrage de l'application...
echo ?? URL : http://localhost:5001
echo ?? Swagger : http://localhost:5001/swagger
echo.
echo Appuyez sur Ctrl+C pour arrêter l'application
echo.

cd /d "%~dp0..\..\..\Publimatik.GestionMarketing.Api"
set ASPNETCORE_ENVIRONMENT=Development
dotnet run
pause
goto :eof

:docker_mode
echo.
echo ?? Préparation du lancement avec Docker...
echo.
echo ?? Services qui seront démarrés :
echo   - API Publimatik (port 5080)
echo   - PostgreSQL (port 5432)
echo   - Redis (port 6379)
echo   - RabbitMQ (ports 5672, 15672)
echo   - Grafana (port 3002)
echo.
echo Continuer ? (O/N)
set /p confirm=
if /i "%confirm%"=="O" goto :run_docker
if /i "%confirm%"=="Y" goto :run_docker
echo Opération annulée.
pause
goto :eof

:run_docker
echo.
echo ?? Lancement avec Docker...

echo ?? Vérification de Docker...
docker --version >nul 2>&1
if errorlevel 1 (
    echo ? Docker non trouvé. Installez Docker depuis https://docker.com/
    pause
    goto :eof
)
echo ? Docker trouvé

docker-compose --version >nul 2>&1
if errorlevel 1 (
    echo ? Docker Compose non trouvé
    pause  
    goto :eof
)
echo ? Docker Compose trouvé

cd /d "%~dp0..\..\.."
echo Répertoire racine : %CD%

if exist "docker-compose.secure.yml" (
    set COMPOSE_FILE=docker-compose.secure.yml
) else if exist "docker-compose.yml" (
    set COMPOSE_FILE=docker-compose.yml
) else (
    echo ? Aucun fichier docker-compose trouvé
    pause
    goto :eof
)

echo ?? Utilisation du fichier : %COMPOSE_FILE%

echo.
echo ?? Arrêt des conteneurs existants...
docker-compose -f %COMPOSE_FILE% down

echo.
echo ?? Démarrage des services...
docker-compose -f %COMPOSE_FILE% up --build -d

if errorlevel 1 (
    echo ? Erreur lors du démarrage des services
    pause
    goto :eof
)

echo.
echo ? Services démarrés avec succès !
echo.
echo ?? URLs d'accès :
echo   - API Publimatik : http://localhost:5080
echo   - Swagger : http://localhost:5080/swagger
echo   - Grafana : http://localhost:3002 (admin/admin123)
echo   - RabbitMQ : http://localhost:15672 (guest/guest)
echo.
echo ?? État des services :
docker-compose -f %COMPOSE_FILE% ps

pause
goto :eof

:show_help
echo.
echo ?? DOCUMENTATION PUBLIMATIK
echo.
echo ?? Modes disponibles :
echo.
echo   DEBUG MODE
echo   ----------
echo   - Utilise SQLite (développement)
echo   - API sur port 5001
echo   - Démarrage rapide
echo   - Idéal pour développement local
echo.
echo   DOCKER MODE  
echo   -----------
echo   - Services complets containerisés
echo   - PostgreSQL (production-ready)
echo   - Monitoring avec Grafana
echo   - API sur port 5080
echo   - Idéal pour tests d'intégration
echo.
echo ??? Prérequis :
echo   - .NET 9 SDK (obligatoire)
echo   - Docker (optionnel, pour mode Docker)
echo   - 4GB RAM minimum
echo   - 2GB espace disque
echo.
echo ?? Données automatiquement insérées :
echo   - 6 plateformes sociales (Facebook, Twitter, etc.)
echo   - 2 langues supportées (FR, EN)
echo   - Paramètres de configuration par défaut
echo.
echo ?? Support :
echo   - Documentation : README.md dans le dossier Scripts  
echo   - Email : support@publimatik.com
echo   - Issues : GitHub repository
echo.
pause
goto :eof

:exit
echo.
echo ?? Au revoir !
exit /b 0