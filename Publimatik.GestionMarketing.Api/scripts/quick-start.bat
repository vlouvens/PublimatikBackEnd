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
echo [3] Aide complète
echo [0] Quitter
echo.
set /p choice=Votre choix (0-3): 

if "%choice%"=="1" (
    echo.
    echo ??? Lancement en mode Debug...
    call deploy-publimatik.bat
) else if "%choice%"=="2" (
    echo.
    echo ?? Lancement avec Docker...
    call deploy-publimatik.bat -m docker
) else if "%choice%"=="3" (
    echo.
    call deploy-publimatik.bat --help
    pause
) else if "%choice%"=="0" (
    echo Au revoir !
    exit /b 0
) else (
    echo.
    echo ? Choix invalide. Veuillez entrer un nombre entre 0 et 3.
    pause
    goto :eof
)

pause