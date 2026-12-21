@echo off
rem Installs the ImmortalClerk generation server: asks for administrator rights, then runs Install-Server.ps1.
rem Options are passed on, for example:  Install.bat -Players 4 -PublicHost myserver.duckdns.org
net session >nul 2>&1
if errorlevel 1 (
  powershell -NoProfile -Command "$a = '%*'; if ($a) { Start-Process -Verb RunAs -FilePath '%~f0' -ArgumentList $a } else { Start-Process -Verb RunAs -FilePath '%~f0' }"
  exit /b
)
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Install-Server.ps1" %*
echo.
pause
