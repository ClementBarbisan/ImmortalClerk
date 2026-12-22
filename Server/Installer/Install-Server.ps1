<#
.SYNOPSIS
    Installs the ImmortalClerk generation server on a Windows computer with an NVIDIA GPU, reachable from the
    internet over HTTPS.

.DESCRIPTION
    - Copies the server (Python, run by Forge's bundled Python: nothing else to install).
    - Gets Forge (images) and Ollama (stories), with their models: from -Source if given (a folder holding
      "forge" and "ollama", such as a full installer package), else downloads them from their official pages.
    - Makes the access keys (one per player), and a self-signed HTTPS certificate.
    - Opens the port in Windows Firewall and registers a task that starts the server with Windows and restarts
      it if it stops.
    - Writes connection.txt: what each player puts in the game to connect.

    Run it from Install.bat (it asks for administrator rights). Run it again to update the server: the keys and
    the certificate are kept.

.EXAMPLE
    .\Install-Server.ps1 -Players 4 -PublicHost myserver.duckdns.org
#>
[CmdletBinding()]
param(
    # Where everything goes (needs about 20 GB).
    [string]$InstallDir = "C:\ImmortalClerkServer",
    # The TCP port players connect to; forward it on the router.
    [int]$Port = 8790,
    # How many access keys to make (one per player or group), the first time.
    [int]$Players = 1,
    # The address players use from the internet (a domain name or the public IP), for connection.txt.
    [string]$PublicHost = "",
    # A folder with "forge" and "ollama" to copy instead of downloading them.
    [string]$Source = "",
    # Use a Forge or Ollama folder where it is, without copying (for a computer that already has them).
    [string]$ForgeFolder = "",
    [string]$OllamaFolder = "",
    # Start the server at Windows startup, even when nobody is logged on (instead of at your logon).
    [switch]$AtStartup,
    # Skip the firewall rule and the startup task (for a test install without administrator rights).
    [switch]$NoSystemChanges,
    # Don't start the server at the end.
    [switch]$NoStart
)

$ErrorActionPreference = "Stop"
$ProgressPreference = "SilentlyContinue"
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

$Here = Split-Path -Parent $MyInvocation.MyCommand.Path
$TaskName = "ImmortalClerk Generation Server"
$FirewallRule = "ImmortalClerk Generation Server"

$ForgeUrl = "https://github.com/lllyasviel/stable-diffusion-webui-forge/releases/download/latest/webui_forge_cu121_torch231.7z"
$SevenZipUrl = "https://www.7-zip.org/a/7zr.exe"
$OllamaUrl = "https://github.com/ollama/ollama/releases/latest/download/ollama-windows-amd64.zip"
$ModelUrl = "https://huggingface.co/stabilityai/sd-turbo/resolve/main/sd_turbo.safetensors"
$ModelFile = "sd_turbo.safetensors"
$StoryModel = "llama3.2:3b"

function Write-Step([string]$text) { Write-Host ""; Write-Host "== $text" -ForegroundColor Cyan }
function Write-Note([string]$text) { Write-Host "   $text" }
function Write-Warn([string]$text) { Write-Host "   ! $text" -ForegroundColor Yellow }

function Test-Admin {
    $identity = [Security.Principal.WindowsIdentity]::GetCurrent()
    return (New-Object Security.Principal.WindowsPrincipal $identity).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
}

# Downloads with curl.exe (built into Windows 10 and 11): progress shown, resumes an interrupted download.
function Get-File([string]$url, [string]$path) {
    if (Test-Path $path) { Write-Note "Already downloaded: $path"; return }
    Write-Note "Downloading $url"
    $partial = "$path.part"
    & curl.exe -L --fail --retry 5 --retry-delay 5 -C - -o $partial $url
    if ($LASTEXITCODE -ne 0) { throw "Download failed ($LASTEXITCODE): $url" }
    Move-Item -Force $partial $path
}

function Copy-Folder([string]$from, [string]$to) {
    Write-Note "Copying $from -> $to"
    & robocopy.exe $from $to /E /NFL /NDL /NJH /NJS /NP /R:2 /W:2 | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "Copy failed ($LASTEXITCODE): $from" }
}

function New-Key {
    $bytes = New-Object byte[] 24
    [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
    return ([Convert]::ToBase64String($bytes)).Replace("+", "-").Replace("/", "_").TrimEnd("=")
}

# ---------------------------------------------------------------- HTTPS certificate (self-signed, 10 years)

function Get-DerLength([int]$n) {
    if ($n -lt 128) { return , ([byte[]]@([byte]$n)) }
    $bytes = [BitConverter]::GetBytes($n); [Array]::Reverse($bytes)
    $i = 0; while ($bytes[$i] -eq 0) { $i++ }
    $bytes = $bytes[$i..($bytes.Length - 1)]
    return , ([byte[]](@([byte](0x80 + $bytes.Length)) + $bytes))
}

function Get-DerInteger([byte[]]$v) {
    $i = 0; while ($i -lt $v.Length - 1 -and $v[$i] -eq 0) { $i++ }
    $v = [byte[]]$v[$i..($v.Length - 1)]
    if ($v[0] -ge 0x80) { $v = [byte[]](@([byte]0) + $v) }
    return [byte[]](@([byte]0x02) + (Get-DerLength $v.Length) + $v)
}

function ConvertTo-Pem([string]$label, [byte[]]$bytes) {
    $b64 = [Convert]::ToBase64String($bytes) -replace '(.{64})', "`$1`n"
    return "-----BEGIN $label-----`n" + $b64.TrimEnd("`n") + "`n-----END $label-----`n"
}

# Makes cert.pem and key.pem (the formats Python reads) and returns the certificate's SHA-256.
function New-ServerCertificate([string]$folder, [string[]]$names) {
    $dns = ($names | Where-Object { $_ -and $_ -notmatch '^[0-9.:]+$' })
    $ips = ($names | Where-Object { $_ -match '^[0-9.:]+$' })
    $san = @()
    foreach ($d in $dns) { $san += "DNS=$d" }
    foreach ($ip in $ips) { $san += "IPAddress=$ip" }
    $ext = @("2.5.29.37={text}1.3.6.1.5.5.7.3.1")
    if ($san.Count -gt 0) { $ext += "2.5.29.17={text}" + ($san -join "&") }
    $cert = New-SelfSignedCertificate -Subject "CN=ImmortalClerk generation server" -KeyAlgorithm RSA -KeyLength 2048 `
        -KeyExportPolicy Exportable -Provider "Microsoft Enhanced RSA and AES Cryptographic Provider" `
        -CertStoreLocation "Cert:\CurrentUser\My" -NotAfter (Get-Date).AddYears(10) -HashAlgorithm SHA256 `
        -KeyUsage DigitalSignature, KeyEncipherment -TextExtension $ext
    try {
        $rsa = [Security.Cryptography.X509Certificates.RSACertificateExtensions]::GetRSAPrivateKey($cert)
        $p = $rsa.ExportParameters($true)
        $body = [byte[]]@()
        foreach ($v in @([byte[]]@(0), $p.Modulus, $p.Exponent, $p.D, $p.P, $p.Q, $p.DP, $p.DQ, $p.InverseQ)) {
            $body += Get-DerInteger $v
        }
        $key = [byte[]](@([byte]0x30) + (Get-DerLength $body.Length) + $body)
        [IO.File]::WriteAllText((Join-Path $folder "key.pem"), (ConvertTo-Pem "RSA PRIVATE KEY" $key))
        [IO.File]::WriteAllText((Join-Path $folder "cert.pem"), (ConvertTo-Pem "CERTIFICATE" $cert.RawData))
    }
    finally {
        # The key lives only in key.pem: remove it from the Windows store.
        Remove-Item -Path ("Cert:\CurrentUser\My\" + $cert.Thumbprint) -DeleteKey -ErrorAction SilentlyContinue
    }
    return Get-CertificateFingerprint (Join-Path $folder "cert.pem")
}

function Get-CertificateFingerprint([string]$pemPath) {
    $pem = [IO.File]::ReadAllText($pemPath)
    $b64 = ($pem -replace '-----[A-Z ]+-----', '' -replace '\s', '')
    $sha = [Security.Cryptography.SHA256]::Create().ComputeHash([Convert]::FromBase64String($b64))
    return (($sha | ForEach-Object { $_.ToString("X2") }) -join "")
}

# Only administrators, SYSTEM and the installing user may read the private key and the keys.
function Protect-File([string]$path) {
    $me = [Security.Principal.WindowsIdentity]::GetCurrent().User.Value
    & icacls.exe $path /inheritance:r /grant:r "*S-1-5-18:F" "*S-1-5-32-544:F" "*${me}:F" | Out-Null
    if ($LASTEXITCODE -ne 0) { Write-Warn "Couldn't restrict access to $path." }
}

# ---------------------------------------------------------------- Checks

Write-Host "ImmortalClerk generation server installer" -ForegroundColor Green
if (-not $NoSystemChanges -and -not (Test-Admin)) {
    throw "Run this from Install.bat, or in an administrator PowerShell (it adds a firewall rule and a startup task)."
}
if ($Players -lt 1) { $Players = 1 }
# An offline package carries forge and ollama next to the installer.
if (-not $Source -and ((Test-Path (Join-Path $Here "forge\run.bat")) -or (Test-Path (Join-Path $Here "ollama\ollama.exe")))) {
    $Source = $Here
}
if ($Source) { $Source = [IO.Path]::GetFullPath($Source) }

Write-Step "Checking the computer"
$gpu = Get-CimInstance Win32_VideoController | Where-Object { $_.Name -match "NVIDIA" } | Select-Object -First 1
if ($gpu) { Write-Note "GPU: $($gpu.Name)" } else { Write-Warn "No NVIDIA GPU found: Forge will be very slow or fail." }
$drive = (Split-Path -Qualifier ([IO.Path]::GetFullPath($InstallDir))).TrimEnd(":")
$free = (Get-PSDrive $drive).Free / 1GB
Write-Note ("Free space on {0}: {1:N0} GB" -f $drive, $free)
if ($free -lt 25 -and -not ($ForgeFolder -and $OllamaFolder)) { Write-Warn "Forge, its model and Ollama need about 20 GB." }

$InstallDir = [IO.Path]::GetFullPath($InstallDir)
$ServerDir = Join-Path $InstallDir "Server"
New-Item -ItemType Directory -Force -Path $ServerDir, (Join-Path $InstallDir "downloads"), (Join-Path $ServerDir "logs") | Out-Null
$Downloads = Join-Path $InstallDir "downloads"

# A running server holds its files: stop it while updating.
if (-not $NoSystemChanges -and (Get-ScheduledTask -TaskName $TaskName -ErrorAction SilentlyContinue)) {
    Write-Note "Stopping the running server to update it."
    Stop-ScheduledTask -TaskName $TaskName -ErrorAction SilentlyContinue
}

# ---------------------------------------------------------------- Forge

Write-Step "Forge (images)"
if ($ForgeFolder) {
    $Forge = [IO.Path]::GetFullPath($ForgeFolder)
    Write-Note "Using Forge where it is: $Forge"
}
else {
    $Forge = Join-Path $InstallDir "forge"
    if (Test-Path (Join-Path $Forge "run.bat")) {
        Write-Note "Already installed: $Forge"
    }
    elseif ($Source -and (Test-Path (Join-Path $Source "forge\run.bat"))) {
        Copy-Folder (Join-Path $Source "forge") $Forge
    }
    else {
        $archive = Join-Path $Downloads "webui_forge.7z"
        Get-File $ForgeUrl $archive
        $sevenZip = "C:\Program Files\7-Zip\7z.exe"
        if (-not (Test-Path $sevenZip)) {
            $sevenZip = Join-Path $Downloads "7zr.exe"
            Get-File $SevenZipUrl $sevenZip
        }
        $unpack = Join-Path $Downloads "forge_unpacked"
        Write-Note "Unpacking Forge (a few minutes)"
        & $sevenZip x $archive "-o$unpack" -y | Out-Null
        if ($LASTEXITCODE -ne 0) { throw "Couldn't unpack $archive" }
        $root = Get-ChildItem $unpack -Recurse -Filter run.bat | Select-Object -First 1
        if (-not $root) { throw "No run.bat in the Forge package." }
        Move-Item $root.DirectoryName $Forge
        Remove-Item -Recurse -Force $unpack -ErrorAction SilentlyContinue
    }
}
if (-not (Test-Path (Join-Path $Forge "system\python\python.exe"))) { throw "No Python in $Forge\system\python." }
# The server drives Forge through its API.
$userBat = Join-Path $Forge "webui\webui-user.bat"
if (Test-Path $userBat) {
    $text = [IO.File]::ReadAllText($userBat)
    if ($text -notmatch "COMMANDLINE_ARGS=.*--api") {
        $text = $text -replace "(?m)^set COMMANDLINE_ARGS=(.*)$", 'set COMMANDLINE_ARGS=$1 --api'
        [IO.File]::WriteAllText($userBat, $text)
        Write-Note "Turned on Forge's API."
    }
}
$models = Join-Path $Forge "webui\models\Stable-diffusion"
New-Item -ItemType Directory -Force -Path $models | Out-Null
if (-not (Test-Path (Join-Path $models $ModelFile))) {
    $copied = $false
    if ($Source) {
        $candidate = Join-Path $Source "forge\webui\models\Stable-diffusion\$ModelFile"
        if (Test-Path $candidate) { Copy-Item $candidate $models; $copied = $true }
    }
    if (-not $copied) {
        Write-Note "Image model (5 GB; SD-Turbo, Stability AI non-commercial licence)"
        Get-File $ModelUrl (Join-Path $models $ModelFile)
    }
}
Write-Note "Model: $ModelFile"

# ---------------------------------------------------------------- Ollama

Write-Step "Ollama (stories)"
if ($OllamaFolder) {
    $Ollama = [IO.Path]::GetFullPath($OllamaFolder)
    Write-Note "Using Ollama where it is: $Ollama"
}
else {
    $Ollama = Join-Path $InstallDir "ollama"
    if (Test-Path (Join-Path $Ollama "ollama.exe")) {
        Write-Note "Already installed: $Ollama"
    }
    elseif ($Source -and (Test-Path (Join-Path $Source "ollama\ollama.exe"))) {
        Copy-Folder (Join-Path $Source "ollama") $Ollama
    }
    else {
        $zip = Join-Path $Downloads "ollama-windows-amd64.zip"
        Get-File $OllamaUrl $zip
        Write-Note "Unpacking Ollama"
        Expand-Archive -Force $zip $Ollama
    }
}
$manifest = Join-Path $Ollama ("models\manifests\registry.ollama.ai\library\" + ($StoryModel -replace ":", "\"))
if (-not (Test-Path $manifest)) {
    Write-Note "Story model $StoryModel (2 GB)"
    $env:OLLAMA_MODELS = Join-Path $Ollama "models"
    $env:OLLAMA_HOST = "127.0.0.1:11436"
    $serve = Start-Process -FilePath (Join-Path $Ollama "ollama.exe") -ArgumentList "serve" -PassThru -WindowStyle Hidden
    try {
        Start-Sleep -Seconds 3
        & (Join-Path $Ollama "ollama.exe") pull $StoryModel
        if ($LASTEXITCODE -ne 0) { throw "Couldn't download $StoryModel" }
    }
    finally {
        Stop-Process -Id $serve.Id -Force -ErrorAction SilentlyContinue
    }
}
Write-Note "Model: $StoryModel"

# ---------------------------------------------------------------- The server

Write-Step "Generation server"
foreach ($file in @("generation_server.py", "start_server.bat")) {
    $from = Join-Path $Here $file
    if (-not (Test-Path $from)) { $from = Join-Path $Here "..\$file" }
    Copy-Item -Force $from $ServerDir
}
Copy-Item -Force (Join-Path $Here "New-PlayerKey.ps1") $ServerDir

$configPath = Join-Path $ServerDir "server_config.json"
$config = $null
if (Test-Path $configPath) { $config = Get-Content -Raw $configPath | ConvertFrom-Json }
$keys = @()
if ($config -and $config.keys) { $keys = @($config.keys) }
if ($keys.Count -eq 0) {
    for ($i = 0; $i -lt $Players; $i++) { $keys += New-Key }
    Write-Note "Made $Players access key(s)."
}
else {
    Write-Note "Kept the $($keys.Count) access key(s)."
}

$certPath = Join-Path $ServerDir "cert.pem"
if ((Test-Path $certPath) -and (Test-Path (Join-Path $ServerDir "key.pem"))) {
    $fingerprint = Get-CertificateFingerprint $certPath
    Write-Note "Kept the HTTPS certificate."
}
else {
    $fingerprint = New-ServerCertificate $ServerDir @($PublicHost, $env:COMPUTERNAME)
    Write-Note "Made an HTTPS certificate."
}

# Paths relative to the server's folder when inside the install, so the folder can be moved.
function Get-RelativeOrFull([string]$path) {
    $full = [IO.Path]::GetFullPath($path).TrimEnd("\")
    if ($full.StartsWith($InstallDir + "\", [StringComparison]::OrdinalIgnoreCase)) {
        return "..\" + $full.Substring($InstallDir.Length + 1)
    }
    return $full
}

$newConfig = [ordered]@{
    host                    = "0.0.0.0"
    port                    = $Port
    keys                    = $keys
    tls                     = [ordered]@{ cert = "cert.pem"; key = "key.pem" }
    start_backends          = $true
    backend_startup_seconds = 900
    request_timeout_seconds = 1800
    forge                   = [ordered]@{ folder = (Get-RelativeOrFull $Forge); checkpoint = $ModelFile }
    ollama                  = [ordered]@{ folder = (Get-RelativeOrFull $Ollama); model = $StoryModel }
}
# Settings changed by hand are kept (limits, GPU reserve, sampler...).
if ($config) {
    foreach ($name in @("limits", "web_origins", "request_timeout_seconds", "backend_startup_seconds")) {
        if ($config.PSObject.Properties[$name]) { $newConfig[$name] = $config.$name }
    }
    foreach ($section in @("forge", "ollama")) {
        if ($config.PSObject.Properties[$section]) {
            foreach ($p in $config.$section.PSObject.Properties) {
                if ($p.Name -ne "folder" -and -not $newConfig[$section].Contains($p.Name)) { $newConfig[$section][$p.Name] = $p.Value }
            }
        }
    }
}
[IO.File]::WriteAllText($configPath, ($newConfig | ConvertTo-Json -Depth 6))
foreach ($secret in @($configPath, (Join-Path $ServerDir "key.pem"))) { Protect-File $secret }
Write-Note "Settings: $configPath"

# ---------------------------------------------------------------- Firewall and startup

$python = Join-Path $Forge "system\python\python.exe"
if (-not $NoSystemChanges) {
    Write-Step "Firewall and startup"
    Get-NetFirewallRule -DisplayName $FirewallRule -ErrorAction SilentlyContinue | Remove-NetFirewallRule
    New-NetFirewallRule -DisplayName $FirewallRule -Direction Inbound -Action Allow -Protocol TCP -LocalPort $Port `
        -Profile Any -Description "Players of ImmortalClerk reach the generation server (HTTPS, key required)." | Out-Null
    Write-Note "Opened TCP port $Port in Windows Firewall."

    $run = Join-Path $ServerDir "run_server_task.cmd"
    $lines = @(
        "@echo off",
        "rem Started by the '$TaskName' task: runs the server, its output in logs\server.log.",
        "cd /d `"%~dp0`"",
        "set NoDefaultCurrentDirectoryInExePath=",
        "`"$python`" -u generation_server.py >> logs\server.log 2>&1"
    )
    [IO.File]::WriteAllText($run, ($lines -join "`r`n") + "`r`n")

    Unregister-ScheduledTask -TaskName $TaskName -Confirm:$false -ErrorAction SilentlyContinue
    $action = New-ScheduledTaskAction -Execute "cmd.exe" -Argument "/c `"$run`"" -WorkingDirectory $ServerDir
    $settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -StartWhenAvailable `
        -RestartCount 999 -RestartInterval (New-TimeSpan -Minutes 1) -ExecutionTimeLimit ([TimeSpan]::Zero) -MultipleInstances IgnoreNew
    if ($AtStartup) {
        $trigger = New-ScheduledTaskTrigger -AtStartup
        $principal = New-ScheduledTaskPrincipal -UserId "SYSTEM" -LogonType ServiceAccount -RunLevel Highest
        Write-Note "The server starts with Windows, even when nobody is logged on."
    }
    else {
        $user = [Security.Principal.WindowsIdentity]::GetCurrent().Name
        $trigger = New-ScheduledTaskTrigger -AtLogOn -User $user
        $principal = New-ScheduledTaskPrincipal -UserId $user -LogonType Interactive -RunLevel Limited
        Write-Note "The server starts when $user logs on."
    }
    Register-ScheduledTask -TaskName $TaskName -Action $action -Trigger $trigger -Settings $settings -Principal $principal `
        -Description "ImmortalClerk generation server (images and stories for the game), port $Port." | Out-Null
}

# ---------------------------------------------------------------- What players need

Write-Step "Connection details"
$localIps = Get-NetIPAddress -AddressFamily IPv4 -ErrorAction SilentlyContinue |
    Where-Object { $_.IPAddress -notmatch '^(127\.|169\.254\.)' -and $_.PrefixOrigin -ne "WellKnown" } |
    Select-Object -ExpandProperty IPAddress
$hostName = if ($PublicHost) { $PublicHost } else { "<your public address>" }
$out = @()
$out += "ImmortalClerk generation server"
$out += "==============================="
$out += ""
$out += "Address from the internet:  https://${hostName}:$Port"
foreach ($ip in $localIps) { $out += "Address on this network:    https://${ip}:$Port" }
$out += "Certificate SHA-256:        $fingerprint"
$out += ""
$out += "Keep this file private: anyone with a key can use this computer's GPU."
$out += ""
for ($i = 0; $i -lt $keys.Count; $i++) {
    $out += "Player $($i + 1)"
    $out += "  key: $($keys[$i])"
    $out += "  start the game with:"
    $out += "    ImmortalClerk.exe -server https://${hostName}:$Port -server-key $($keys[$i]) -server-cert $fingerprint"
    $out += "  or save as generationServer.json next to ImmortalClerk.exe:"
    $out += "    {`"url`": `"https://${hostName}:$Port`", `"key`": `"$($keys[$i])`", `"cert`": `"$fingerprint`"}"
    $out += ""
}
$out += "To reach it from the internet:"
$out += "  1. On your router, forward TCP port $Port to this computer ($($localIps -join ', '))."
$out += "     Give this computer a fixed address on the network (a DHCP reservation in the router)."
$out += "  2. Find your public address (the router's status page), or use a free dynamic DNS name"
$out += "     if it changes, and run the installer again with -PublicHost <name>."
$out += "  3. Add a player: run Server\New-PlayerKey.ps1 (then restart the server)."
$out += ""
$out += "Logs: $ServerDir\logs\server.log"
$connection = Join-Path $InstallDir "connection.txt"
[IO.File]::WriteAllText($connection, ($out -join "`r`n") + "`r`n")
Protect-File $connection
Write-Note "Written to $connection"

if (-not $NoSystemChanges -and -not $NoStart) {
    Write-Step "Starting"
    Start-ScheduledTask -TaskName $TaskName
    Write-Note "The server is starting; Forge's first start installs its packages (10-20 minutes)."
    Write-Note "Follow it in $ServerDir\logs\server.log"
}
Write-Host ""
Write-Host "Done." -ForegroundColor Green
