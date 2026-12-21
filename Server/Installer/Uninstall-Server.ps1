<#
.SYNOPSIS
    Removes the generation server's startup task and firewall rule. With -DeleteFiles, also deletes the install
    folder (Forge, Ollama, their models, the keys and the certificate).
#>
param([string]$InstallDir = "C:\ImmortalClerkServer", [switch]$DeleteFiles)
$ErrorActionPreference = "Stop"
$name = "ImmortalClerk Generation Server"
if (Get-ScheduledTask -TaskName $name -ErrorAction SilentlyContinue) {
    Stop-ScheduledTask -TaskName $name -ErrorAction SilentlyContinue
    Unregister-ScheduledTask -TaskName $name -Confirm:$false
    Write-Host "Removed the startup task."
}
Get-NetFirewallRule -DisplayName $name -ErrorAction SilentlyContinue | Remove-NetFirewallRule
Write-Host "Removed the firewall rule."
# The server's Forge and Ollama keep running until stopped: stop the ones from this install.
Get-CimInstance Win32_Process | Where-Object { $_.ExecutablePath -and $_.ExecutablePath.StartsWith($InstallDir, [StringComparison]::OrdinalIgnoreCase) } |
    ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }
if ($DeleteFiles -and (Test-Path $InstallDir)) {
    Remove-Item -Recurse -Force $InstallDir
    Write-Host "Deleted $InstallDir."
}
elseif (Test-Path $InstallDir) {
    Write-Host "The files are still in $InstallDir (run with -DeleteFiles to delete them)."
}
