@echo off
REM Sauvegarde de la base agence_bus (Membre 4)
set SERVEUR=192.168.1.10
set UTILISATEUR=membre4
set BASE=agence_bus
set DOSSIER=%~dp0backups
if not exist "%DOSSIER%" mkdir "%DOSSIER%"
set HORODATAGE=%date:~6,4%-%date:~3,2%-%date:~0,2%_%time:~0,2%-%time:~3,2%
set HORODATAGE=%HORODATAGE: =0%
mysqldump -h %SERVEUR% -u %UTILISATEUR% -p %BASE% > "%DOSSIER%\%BASE%_%HORODATAGE%.sql"
echo Sauvegarde terminee : %DOSSIER%
pause