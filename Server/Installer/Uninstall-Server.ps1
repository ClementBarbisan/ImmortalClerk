<#
.SYNOPSIS
    Removes the generation server's scheduled task and firewall rule. With -DeleteFiles, also deletes the install
    folder (Forge, Ollama, their models, the keys and the certificate).
    Run from the game's project, it never deletes files: the server's folder is the project itself.
    A relative -InstallDir starts from the folder of this script, as in Install-Server.ps1.
#>
param([string]$InstallDir = "", [switch]$DeleteFiles)
$ErrorActionPreference = "Stop"
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
if (-not $InstallDir) {
    $InstallDir = "ImmortalClerkServer"
    if (-not (Test-Path (Join-Path $here "generation_server.py")) -and (Test-Path (Join-Path (Split-Path -Parent $here) "generation_server.py"))) {
        $InstallDir = Split-Path -Parent (Split-Path -Parent $here)
    }
}
$InstallDir = [IO.Path]::GetFullPath([IO.Path]::Combine($here, $InstallDir)).TrimEnd("\")
$name = "ImmortalClerk Generation Server"
if (Get-ScheduledTask -TaskName $name -ErrorAction SilentlyContinue) {
    Stop-ScheduledTask -TaskName $name -ErrorAction SilentlyContinue
    Unregister-ScheduledTask -TaskName $name -Confirm:$false
    Write-Host "Removed the scheduled task."
}
Get-NetFirewallRule -DisplayName $name -ErrorAction SilentlyContinue | Remove-NetFirewallRule
Write-Host "Removed the firewall rule."
# The server's Forge and Ollama keep running until stopped: stop the ones from this install.
Get-CimInstance Win32_Process | Where-Object { $_.ExecutablePath -and (
        $_.ExecutablePath.StartsWith($InstallDir + "\forge\", [StringComparison]::OrdinalIgnoreCase) -or
        $_.ExecutablePath.StartsWith($InstallDir + "\ollama\", [StringComparison]::OrdinalIgnoreCase)) } |
    ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }
# Only a folder made by the installer may be deleted, never the game's project (or any other folder).
$isInstall = (Test-Path (Join-Path $InstallDir "Server\generation_server.py")) -and
    -not (Test-Path (Join-Path $InstallDir "Server\Installer")) -and -not (Test-Path (Join-Path $InstallDir ".git"))
if ($DeleteFiles -and (Test-Path $InstallDir) -and -not $isInstall) {
    Write-Host "Nothing deleted: $InstallDir isn't a folder made by the installer (it may be the game's project)."
}
elseif ($DeleteFiles -and (Test-Path $InstallDir)) {
    Remove-Item -Recurse -Force $InstallDir
    Write-Host "Deleted $InstallDir."
}
elseif (Test-Path $InstallDir) {
    Write-Host "The files are still in $InstallDir (run with -DeleteFiles to delete them)."
}
