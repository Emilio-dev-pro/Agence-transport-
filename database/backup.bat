@echo off
setlocal
REM ==========================================================================
REM Sauvegarde de la base AgenceBus avec mysqldump (Membre 4)
REM
REM Usage :  backup.bat [serveur] [utilisateur] [base] [port]
REM   ex. :  backup.bat 192.168.1.10 membre4 agence_bus 3306
REM Sans argument : serveur local 127.0.0.1, utilisateur root, base
REM agence_bus, port 3306 (cas du PC hote, double-clic sur le fichier).
REM
REM Le mot de passe est demande par mysqldump : il n'est jamais ecrit ici.
REM Tache planifiee (sans clavier) : definir la variable MYSQL_PWD avant de
REM lancer le script ; le mot de passe n'est alors pas demande.
REM Le fichier est cree dans database\backups\ (ignore par Git) sous le nom
REM agence_bus_AAAA-MM-JJ_HH-MM.sql. Pour restaurer :
REM   mysql -h SERVEUR -u UTILISATEUR -p agence_bus < backups\fichier.sql
REM ==========================================================================

set "SERVEUR=%~1"
if "%SERVEUR%"=="" set "SERVEUR=127.0.0.1"
set "UTILISATEUR=%~2"
if "%UTILISATEUR%"=="" set "UTILISATEUR=root"
set "BASE=%~3"
if "%BASE%"=="" set "BASE=agence_bus"
set "PORT=%~4"
if "%PORT%"=="" set "PORT=3306"

REM mysqldump : dans le PATH, sinon dans le dossier d'installation de MySQL
set "MYSQLDUMP="
where mysqldump >nul 2>nul && set "MYSQLDUMP=mysqldump"
if not defined MYSQLDUMP (
    for /d %%D in ("%ProgramFiles%\MySQL\MySQL Server *") do (
        if exist "%%D\bin\mysqldump.exe" set "MYSQLDUMP=%%D\bin\mysqldump.exe"
    )
)
if not defined MYSQLDUMP (
    echo ERREUR : mysqldump introuvable. Installez MySQL Server ou ajoutez
    echo son dossier bin au PATH ^(voir database\INSTALL_MYSQL.txt^).
    goto :fin_erreur
)

REM Date et heure independantes de la langue de Windows
for /f %%T in ('powershell -NoProfile -Command "Get-Date -Format yyyy-MM-dd_HH-mm"') do set "HORODATAGE=%%T"

set "DOSSIER=%~dp0backups"
if not exist "%DOSSIER%" mkdir "%DOSSIER%"
set "FICHIER=%DOSSIER%\%BASE%_%HORODATAGE%.sql"

set "DEMANDE_MDP=-p"
if defined MYSQL_PWD set "DEMANDE_MDP="

echo Sauvegarde de la base %BASE% sur %SERVEUR%:%PORT% (utilisateur %UTILISATEUR%)...
"%MYSQLDUMP%" --host=%SERVEUR% --port=%PORT% --user=%UTILISATEUR% %DEMANDE_MDP% ^
    --single-transaction --routines --triggers --default-character-set=utf8mb4 ^
    --result-file="%FICHIER%" %BASE%
if errorlevel 1 (
    if exist "%FICHIER%" del "%FICHIER%"
    echo ERREUR : la sauvegarde a echoue ^(serveur, mot de passe ou nom de base^).
    goto :fin_erreur
)

echo Sauvegarde terminee : %FICHIER%
if "%~1"=="" pause
exit /b 0

:fin_erreur
if "%~1"=="" pause
exit /b 1
