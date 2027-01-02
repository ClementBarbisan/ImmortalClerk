<#
.SYNOPSIS
    Adds an access key for a new player to the generation server, and prints what they put in the game.
    Restart the server afterwards (or the computer).
.EXAMPLE
    .\New-PlayerKey.ps1 -PublicHost myserver.duckdns.org
#>
param([string]$PublicHost = "<your public address>")
$ErrorActionPreference = "Stop"
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
# In the game's project, this script is in Server\Installer and the server in the folder above.
if (-not (Test-Path (Join-Path $here "server_config.json"))) { $here = Split-Path -Parent $here }
$configPath = Join-Path $here "server_config.local.json"
if (-not (Test-Path $configPath)) { $configPath = Join-Path $here "server_config.json" }
$config = Get-Content -Raw $configPath | ConvertFrom-Json
$bytes = New-Object byte[] 24
[Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
$key = ([Convert]::ToBase64String($bytes)).Replace("+", "-").Replace("/", "_").TrimEnd("=")
$config.keys = @($config.keys) + $key
[IO.File]::WriteAllText($configPath, ($config | ConvertTo-Json -Depth 6))

$pem = [IO.File]::ReadAllText((Join-Path $here "cert.pem"))
$der = [Convert]::FromBase64String(($pem -replace '-----[A-Z ]+-----', '' -replace '\s', ''))
$fingerprint = ([Security.Cryptography.SHA256]::Create().ComputeHash($der) | ForEach-Object { $_.ToString("X2") }) -join ""
$url = "https://${PublicHost}:$($config.port)"
Write-Host "New key added ($(@($config.keys).Count) in all). Restart the server for it to work."
Write-Host ""
Write-Host "The player starts the game with:"
Write-Host "  ImmortalClerk.exe -server $url -server-key $key -server-cert $fingerprint"
Write-Host "or saves as generationServer.json next to ImmortalClerk.exe:"
Write-Host "  {`"url`": `"$url`", `"key`": `"$key`", `"cert`": `"$fingerprint`"}"
Write-Host ""
Write-Host "To take access away, delete the key from `"keys`" in $configPath and restart the server."
