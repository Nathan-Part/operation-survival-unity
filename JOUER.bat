@echo off
rem Ouvre Unity et lance le jeu directement sur l'accueil.
set "UNITY=C:\Program Files\Unity\Hub\Editor\6000.5.2f1\Editor\Unity.exe"
if not exist "%UNITY%" (
  echo Unity 6000.5.2f1 est introuvable.
  pause
  exit /b 1
)
tasklist /fi "imagename eq Unity.exe" | find /i "Unity.exe" >nul
if not errorlevel 1 (
  echo Unity est deja ouvert. Dans Unity, clique sur le menu Tools, puis Game, puis Jouer.
  pause
  exit /b 1
)
start "" "%UNITY%" -projectPath "%~dp0." -executeMethod Game.Runtime.Editor.PlayGame.PlayOnStartup
