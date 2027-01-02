@echo off
rem Removes the server's scheduled task and firewall rule (add -DeleteFiles to delete everything).
net session >nul 2>&1
if errorlevel 1 (
  powershell -NoProfile -Command "$a = '%*'; if ($a) { Start-Process -Verb RunAs -FilePath '%~f0' -ArgumentList $a } else { Start-Process -Verb RunAs -FilePath '%~f0' }"
  exit /b
)
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Uninstall-Server.ps1" %*
pause
