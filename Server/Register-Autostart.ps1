<#
.SYNOPSIS
    Starts the generation server silently (no window) every time you log on, and restarts it if it stops.

.DESCRIPTION
    Registers the Windows task "ImmortalClerk Generation Server", which runs the server with Forge's windowless
    Python (pythonw.exe) in silent mode. Forge and Ollama start hidden too. Everything goes to Server\logs:
    server.log, forge.log, ollama.log.

    One command, from the project folder:
        powershell -ExecutionPolicy Bypass -File Server\Register-Autostart.ps1 -StartNow

.PARAMETER StartNow
    Also start it now, without waiting for the next logon.
.PARAMETER Remove
    Remove the task (and stop the server it started).
.PARAMETER Python
    The Python to use. Default: pythonw.exe of the Forge next to this folder (..\forge).
#>
param([switch]$StartNow, [switch]$Remove, [string]$Python = "")
$ErrorActionPreference = "Stop"
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$name = "ImmortalClerk Generation Server"

function Stop-Server {
    Stop-ScheduledTask -TaskName $name -ErrorAction SilentlyContinue
    # Stops the server itself; Forge and Ollama it started keep running until closed or logoff.
    Get-CimInstance Win32_Process | Where-Object {
        $_.CommandLine -and ($_.CommandLine -match 'generation_server\.py')
    } | ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }
}

if ($Remove) {
    Stop-Server
    Unregister-ScheduledTask -TaskName $name -Confirm:$false -ErrorAction SilentlyContinue
    Write-Host "Removed '$name': the server no longer starts at logon."
    Write-Host "Forge and Ollama, if running, keep running until you close them or log off."
    return
}

if (-not $Python) { $Python = Join-Path $here "..\forge\system\python\pythonw.exe" }
$Python = [IO.Path]::GetFullPath($Python)
if (-not (Test-Path $Python)) { throw "No Python at $Python (pass -Python <path to pythonw.exe>)." }
$script = Join-Path $here "generation_server.py"
if (-not (Test-Path $script)) { throw "No generation_server.py in $here." }
New-Item -ItemType Directory -Force -Path (Join-Path $here "logs") | Out-Null

$user = [Security.Principal.WindowsIdentity]::GetCurrent().Name
$action = New-ScheduledTaskAction -Execute $Python -Argument "`"$script`" --silent" -WorkingDirectory $here
$trigger = New-ScheduledTaskTrigger -AtLogOn -User $user
$principal = New-ScheduledTaskPrincipal -UserId $user -LogonType Interactive -RunLevel Limited
$settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -StartWhenAvailable `
    -RestartCount 999 -RestartInterval (New-TimeSpan -Minutes 1) -ExecutionTimeLimit ([TimeSpan]::Zero) -MultipleInstances IgnoreNew
try {
    Register-ScheduledTask -TaskName $name -Action $action -Trigger $trigger -Principal $principal -Settings $settings `
        -Description "ImmortalClerk generation server, silent (logs in $here\logs)." -Force | Out-Null
}
catch {
    throw "Couldn't register the task ($($_.Exception.Message)). Try again from an administrator PowerShell."
}
Write-Host "Registered '$name': the server starts silently when $user logs on."
Write-Host "Logs: $here\logs\server.log (and forge.log, ollama.log)"

if ($StartNow) {
    Start-ScheduledTask -TaskName $name
    Write-Host "Started. Forge takes a minute or two before pictures can be made."
}
Write-Host "Stop it:    Stop-ScheduledTask -TaskName '$name'   (Forge and Ollama keep running)"
Write-Host "Remove it:  powershell -ExecutionPolicy Bypass -File `"$($MyInvocation.MyCommand.Path)`" -Remove"
