<#
.SYNOPSIS
    Installs the ImmortalClerk generation server on a Windows computer with an NVIDIA GPU, reachable from the
    internet over HTTPS.

.DESCRIPTION
    - Copies the server (Python, run by Forge's bundled Python: nothing else to install).
    - Gets Forge (images) and Ollama (stories), with their models: from -Source if given (a folder holding
      "forge" and "ollama", such as a full installer package), else downloads them from their official pages.
      Models already on this computer are found, checked and copied instead of downloaded.
      With -ShareOllama, the stories come from the Ollama already on this computer instead: its model is used
      where it is, and downloaded only if it isn't there.
    - Runs both models on the GPU if it has room for them, else the stories on the processor.
    - Makes the access keys (one per player), and a self-signed HTTPS certificate.
    - Opens the port in Windows Firewall and registers a task that runs the server and restarts it if it
      stops. The task only starts by hand, unless -AtStartup is given.
    - Writes connection.txt: what each player puts in the game to connect.

    Run it from Install.bat (it asks for administrator rights). Run it again to update the server: the keys and
    the certificate are kept.

.EXAMPLE
    .\Install-Server.ps1 -Players 4 -PublicHost myserver.duckdns.org

.EXAMPLE
    .\Install-Server.ps1 -ShareOllama
#>
[CmdletBinding()]
param(
    # Where everything goes (needs about 20 GB). Like every folder below, a relative path starts from the
    # folder of this script. Default: run from the game's project (Server\Installer), the project itself, with its
    # Server, forge and ollama folders; run from an installer package, ImmortalClerkServer next to Install.bat.
    [string]$InstallDir = "",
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
    # Minutes to look on this computer's drives for models it already has, before downloading them (0: only the
    # usual folders).
    [double]$SearchMinutes = 3,
    # Where the story model runs. Auto: on the GPU if it has room for both models, else on the processor.
    [ValidateSet("Auto", "GPU", "CPU")]
    [string]$StoriesOn = "Auto",
    # Take the stories from the Ollama already running on this computer (the usual one, port 11434) instead of
    # installing another: several projects then share one loaded model. Updates remember it; -OwnOllama goes
    # back to the server's own.
    [switch]$ShareOllama,
    [switch]$OwnOllama,
    [int]$SharedOllamaPort = 11434,
    # The story model. Default: gemma3:4b. Updates keep the one in use, except the old default (llama3.2:3b), which
    # they replace: name it here to keep it.
    [string]$StoryModel = "",
    # The players come through a web server or tunnel on this computer that does the HTTPS (Apache, cloudflared):
    # listen on 127.0.0.1 only, in HTTP, with no firewall rule. Remembered the next times.
    [switch]$BehindProxy,
    # Start the server with Windows, even when nobody is logged on. Without it, the server only starts by hand.
    [switch]$AtStartup,
    # Skip the firewall rule and the scheduled task (for a test install without administrator rights).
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
# The published model, and the half-size copy halve_model.py makes of it, which Forge uses: half the disk, half the
# memory while it loads.
$FullModelFile = "sd_turbo.safetensors"
$ModelFile = "sd_turbo_fp16.safetensors"
# To recognise them on this computer, the lighter first.
$ModelCopies = @(
    [pscustomobject]@{ Name = $ModelFile; Size = 2607364064; Sha256 = "6b33199dfab91d92b9b5b9377200ff1b78d5a8106a8873fdfb82a73322b6a251" },
    [pscustomobject]@{ Name = $FullModelFile; Size = 5214561328; Sha256 = "3f067a1b943cf162f2b8f8588f6cf5824bd5b4c7d1d88d87164b9ca123616549" }
)
# The story model the game is made for, and the one installed before it.
$DefaultStoryModel = "gemma3:4b"
$OldStoryModel = "llama3.2:3b"
# What the installer knows of the story models: their download, and how Ollama describes them (to know what a model
# only called "latest" is).
$StoryModels = @{
    "llama3.2:3b" = [pscustomobject]@{ GB = "2 GB"; Type = "3.2B" }
    "gemma3:4b"   = [pscustomobject]@{ GB = "3.3 GB"; Type = "3.9B" }
}

function Write-Step([string]$text) { Write-Host ""; Write-Host "== $text" -ForegroundColor Cyan }
function Write-Note([string]$text) { Write-Host "   $text" }
function Write-Warn([string]$text) { Write-Host "   ! $text" -ForegroundColor Yellow }

# A relative path starts from the installer's folder, not the current one (System32 after the administrator prompt).
function Resolve-Folder([string]$path) { return [IO.Path]::GetFullPath([IO.Path]::Combine($Here, $path)).TrimEnd("\") }

function Test-Admin {
    $identity = [Security.Principal.WindowsIdentity]::GetCurrent()
    return (New-Object Security.Principal.WindowsPrincipal $identity).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
}

# Downloads with curl.exe (built into Windows 10 and 11): progress shown, resumes an interrupted download.
function Get-File([string]$url, [string]$path) {
    if (Test-Path $path) { Write-Note "Already downloaded: $path"; return }
    New-Item -ItemType Directory -Force -Path (Split-Path -Parent $path) | Out-Null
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

# ---------------------------------------------------------------- Models already on this computer

# The real size of a file, even through a link (Hugging Face's cache is made of links); -1 if it can't be read.
function Get-FileSize([string]$path) {
    try {
        $stream = New-Object IO.FileStream $path, ([IO.FileMode]::Open), ([IO.FileAccess]::Read), ([IO.FileShare]"ReadWrite, Delete")
        try { return $stream.Length } finally { $stream.Dispose() }
    }
    catch { return -1 }
}

function Test-Sha256([string]$path, [string]$expected) {
    try { return (Get-FileHash -LiteralPath $path -Algorithm SHA256 -ErrorAction Stop).Hash -eq $expected }
    catch { return $false }
}

# Copies under another name first: an interrupted copy is never taken for the whole file.
function Copy-Whole([string]$from, [string]$to) {
    New-Item -ItemType Directory -Force -Path (Split-Path -Parent $to) | Out-Null
    [IO.File]::Copy($from, "$to.copying", $true)
    Move-Item -Force -LiteralPath "$to.copying" $to
}

# The story model in an Ollama "models" folder: its manifest and files, or nothing if any of them is missing.
function Get-StoryModel([string]$store) {
    $name, $tag = $StoryModel -split ":"
    foreach ($library in @("manifests\registry.ollama.ai\library", "manifests-v2\ollama.com\library")) {
        # "ollama pull llama3.2" names the same model "latest".
        foreach ($t in @($tag, "latest")) {
            $manifest = Join-Path $store "$library\$name\$t"
            if (-not (Test-Path -LiteralPath $manifest -PathType Leaf)) { continue }
            try { $content = [IO.File]::ReadAllText($manifest) | ConvertFrom-Json } catch { continue }
            $files = @()
            $whole = $true
            foreach ($layer in @($content.config) + @($content.layers)) {
                if ("$($layer.digest)" -notmatch '^sha256:([0-9a-f]{64})$') { $whole = $false; break }
                $file = Join-Path $store "blobs\sha256-$($Matches[1])"
                if ((Get-FileSize $file) -ne $layer.size) {
                    # Newer versions of Ollama also list a manifest they keep elsewhere: not one of the model's files.
                    if ("$($layer.mediaType)" -match 'manifest') { continue }
                    $whole = $false; break
                }
                $files += [pscustomobject]@{ Path = $file; Sha256 = $Matches[1] }
            }
            if (-not $whole -or $files.Count -lt 2) { continue }
            # "latest" could be another size of the model.
            if ($t -ne $tag) {
                $known = $StoryModels[$StoryModel]
                if (-not $known -or [IO.File]::ReadAllText($files[0].Path) -notmatch ('"model_type":"' + [regex]::Escape($known.Type) + '"')) { continue }
            }
            return [pscustomobject]@{ Store = $store; Manifest = $manifest; Files = $files }
        }
    }
}

# Looks for the models in the folders where the usual programs keep them, then on every local drive, the folders
# nearest the root first, until both are found or the time is up.
function Find-Models([bool]$wantImage, [bool]$wantStory, [string[]]$roots, [string[]]$stores, [string[]]$folders, [double]$minutes) {
    $found = [pscustomobject]@{ Image = $null; Story = $null; Complete = $true }
    $isImage = { param($path, $copy) (Get-FileSize $path) -eq $copy.Size -and (Test-Sha256 $path $copy.Sha256) }
    if ($wantStory) {
        foreach ($store in $stores) {
            if ($store -and -not $found.Story) { $found.Story = Get-StoryModel $store }
        }
    }
    if ($wantImage) {
        foreach ($folder in $folders) {
            if ($found.Image -or -not $folder) { continue }
            foreach ($copy in $ModelCopies) {
                foreach ($path in @(Get-Item (Join-Path $folder $copy.Name) -ErrorAction SilentlyContinue)) {
                    if (-not $found.Image -and (& $isImage $path.FullName $copy)) { $found.Image = $path.FullName }
                }
            }
        }
    }
    $missing = { ($wantImage -and -not $found.Image) -or ($wantStory -and -not $found.Story) }
    if (-not (& $missing) -or $minutes -le 0 -or -not $roots) { return $found }

    Write-Note ("Looking on {0} (up to {1} min)" -f ($roots -join ", "), $minutes)
    $skip = New-Object 'Collections.Generic.HashSet[string]' ([StringComparer]::OrdinalIgnoreCase)
    foreach ($name in @("Windows", "`$Recycle.Bin", "System Volume Information", "WindowsApps", "node_modules", ".git")) {
        [void]$skip.Add($name)
    }
    $queue = New-Object 'Collections.Generic.Queue[string]'
    foreach ($root in $roots) { $queue.Enqueue($root) }
    $clock = [Diagnostics.Stopwatch]::StartNew()
    while ($queue.Count -gt 0 -and (& $missing)) {
        if ($clock.Elapsed.TotalMinutes -ge $minutes) { $found.Complete = $false; break }
        $folder = $queue.Dequeue()
        try {
            if ($wantImage) {
                foreach ($copy in $ModelCopies) {
                    $path = [IO.Path]::Combine($folder, $copy.Name)
                    if (-not $found.Image -and [IO.File]::Exists($path) -and (& $isImage $path $copy)) { $found.Image = $path }
                }
            }
            foreach ($child in (New-Object IO.DirectoryInfo $folder).EnumerateDirectories()) {
                # Links could go round in circles; cloud folders would download what they hold.
                if ($child.Attributes -band [IO.FileAttributes]::ReparsePoint) { continue }
                if ($skip.Contains($child.Name)) { continue }
                if ($child.Name -eq "manifests" -and $wantStory -and -not $found.Story) { $found.Story = Get-StoryModel $folder }
                $queue.Enqueue($child.FullName)
            }
        }
        catch { } # Not ours to read, or gone meanwhile.
    }
    return $found
}

# ---------------------------------------------------------------- The computer's own Ollama

# The names of the models the shared Ollama has; an error if it doesn't answer.
function Get-SharedModels {
    try { $tags = Invoke-RestMethod "http://127.0.0.1:$SharedOllamaPort/api/tags" -TimeoutSec 10 }
    catch {
        throw ("No Ollama answers on port $SharedOllamaPort. Start Ollama (from the Start menu) and run this again, " +
            "or run it with -OwnOllama to install the server's own.")
    }
    return @($tags.models | ForEach-Object { "$($_.name)" })
}

# Has the shared Ollama download the model, showing its progress.
function Install-SharedModel {
    $request = @{ model = $StoryModel } | ConvertTo-Json -Compress
    $last = ""
    $request | & curl.exe -sS -N --fail "http://127.0.0.1:$SharedOllamaPort/api/pull" -d "@-" | ForEach-Object {
        try { $line = $_ | ConvertFrom-Json } catch { return }
        if ($line.error) { Write-Warn $line.error; return }
        $text = "$($line.status)"
        if ($line.total) { $text = "{0:N0}% of {1:N1} GB" -f ([Math]::Floor(10 * $line.completed / $line.total) * 10), ($line.total / 1GB) }
        if ($text -ne $last) { Write-Note $text; $last = $text }
    }
    if ((Get-SharedModels) -notcontains $StoryModel) { throw "Couldn't download $StoryModel" }
}

# ---------------------------------------------------------------- Graphics card

# The NVIDIA card with the most memory (Name, MemoryMB, Driver), or nothing.
function Get-NvidiaGpu {
    $smi = Get-Command nvidia-smi.exe -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($smi) {
        $lines = try { & $smi.Source --query-gpu=name,memory.total,driver_version --format=csv,noheader,nounits } catch { @() }
        $cards = foreach ($line in $lines) {
            $parts = "$line" -split "\s*,\s*"
            if ($parts.Count -eq 3 -and $parts[1] -match '^\d+$') {
                [pscustomobject]@{ Name = $parts[0]; MemoryMB = [int]$parts[1]; Driver = $parts[2] }
            }
        }
        if ($cards) { return $cards | Sort-Object MemoryMB -Descending | Select-Object -First 1 }
    }
    # Windows knows the card, but its driver doesn't answer: the memory is unknown.
    $card = Get-CimInstance Win32_VideoController | Where-Object { $_.Name -match "NVIDIA" } | Select-Object -First 1
    if ($card) { return [pscustomobject]@{ Name = $card.Name; MemoryMB = 0; Driver = "" } }
}

# True if the stories should run on the processor: both models need about 7 GB of the card's memory, and the
# pictures, far slower without a GPU, go first.
function Test-StoriesOnCpu($gpu) {
    return (-not $gpu) -or $gpu.MemoryMB -lt 7500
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

# Git refuses a repository owned by another account ("dubious ownership"), which stops Forge at startup: what the
# installer unpacks as administrator belongs to Administrators. Gives Forge's repositories to the account that runs
# the server. Git only looks at the owner of the repository's folder and of its .git.
function Set-RepositoryOwner([string]$webui) {
    $owner = if ($AtStartup) { "S-1-5-32-544" } else { [Security.Principal.WindowsIdentity]::GetCurrent().User.Value }
    $repos = @($webui) + @("repositories", "extensions" | ForEach-Object {
        Get-ChildItem (Join-Path $webui $_) -Directory -ErrorAction SilentlyContinue | Select-Object -ExpandProperty FullName })
    foreach ($repo in $repos) {
        $git = Join-Path $repo ".git"
        if (-not (Test-Path $git)) { continue }
        foreach ($path in @($repo, $git)) {
            if ((Get-Acl $path).GetOwner([Security.Principal.SecurityIdentifier]).Value -eq $owner) { continue }
            & icacls.exe $path /setowner "*$owner" /Q | Out-Null
            if ($LASTEXITCODE -ne 0) { Write-Warn "Couldn't change the owner of ${path}: Forge may stop with 'dubious ownership'." }
        }
    }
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
if ($Source) { $Source = Resolve-Folder $Source }
# In the game's project, the server's files are in the folder above this one; in a package, next to this script.
$Project = ""
if (-not (Test-Path (Join-Path $Here "generation_server.py")) -and (Test-Path (Join-Path (Split-Path -Parent $Here) "generation_server.py"))) {
    $Project = Split-Path -Parent (Split-Path -Parent $Here)
}
if (-not $InstallDir) { $InstallDir = if ($Project) { $Project } else { "ImmortalClerkServer" } }
$InstallDir = Resolve-Folder $InstallDir
$InProject = $Project -and $InstallDir -eq $Project

Write-Step "Checking the computer"
$gpu = Get-NvidiaGpu
if (-not $gpu) { Write-Warn "No NVIDIA GPU found: Forge will be very slow or fail." }
elseif ($gpu.MemoryMB -eq 0) { Write-Warn "$($gpu.Name) found, but its driver doesn't answer: install NVIDIA's latest driver." }
else {
    Write-Note ("GPU: {0}, {1:N0} GB, driver {2}" -f $gpu.Name, ($gpu.MemoryMB / 1024), $gpu.Driver)
    if ($gpu.MemoryMB -lt 3900) { Write-Warn "The image model needs about 4 GB of GPU memory: pictures will be slow or fail." }
    if ($gpu.Driver -match '^(\d+)' -and [int]$Matches[1] -lt 528) {
        Write-Warn "This NVIDIA driver is too old for Forge (CUDA 12.1): update it."
    }
}
$drive = (Split-Path -Qualifier $InstallDir).TrimEnd(":")
$free = (Get-PSDrive $drive).Free / 1GB
Write-Note ("Free space on {0}: {1:N0} GB" -f $drive, $free)
if ($free -lt 25 -and -not ($ForgeFolder -and $OllamaFolder)) { Write-Warn "Forge, its model and Ollama need about 20 GB." }

Write-Note "Install folder: $InstallDir"
$ServerDir = Join-Path $InstallDir "Server"
# In the project, server_config.json is in Git and is for running on this computer only: the settings with the keys
# go to server_config.local.json, which Git ignores. The first time, they start from server_config.json.
$configName = "server_config.json"
$oldConfigPath = Join-Path $ServerDir $configName
if ($InProject) {
    $configName = "server_config.local.json"
    if (Test-Path (Join-Path $ServerDir $configName)) { $oldConfigPath = Join-Path $ServerDir $configName }
}
$configPath = Join-Path $ServerDir $configName
$config = $null
if (Test-Path $oldConfigPath) { $config = Get-Content -Raw $oldConfigPath | ConvertFrom-Json }
if ($config -and $configPath -eq $oldConfigPath -and $config.host -in "127.0.0.1", "localhost") { $BehindProxy = $true }

# Whose Ollama and which story model: as asked, else as already set.
$wasShared = [bool]($config -and $config.ollama -and $config.ollama.start -eq $false)
if ($ShareOllama -and ($OwnOllama -or $OllamaFolder)) { throw "Choose either -ShareOllama, or the server's own Ollama (-OwnOllama, -OllamaFolder)." }
$Shared = [bool]$ShareOllama -or ($wasShared -and -not $OwnOllama -and -not $OllamaFolder)
if ($Shared -and $wasShared -and $config.ollama.port -and -not $PSBoundParameters.ContainsKey("SharedOllamaPort")) {
    $SharedOllamaPort = [int]$config.ollama.port
}
if (-not $StoryModel) {
    $StoryModel = $DefaultStoryModel
    if ($Shared -eq $wasShared -and $config -and $config.ollama.model) {
        if (-not $Shared -and $config.ollama.model -eq $OldStoryModel) {
            Write-Note "The stories change from $OldStoryModel to $DefaultStoryModel (-StoryModel $OldStoryModel to keep the old one)."
        }
        else { $StoryModel = $config.ollama.model }
    }
}
if ($StoryModel -notmatch ":") { $StoryModel += ":latest" }
$storySize = if ($StoryModels[$StoryModel]) { $StoryModels[$StoryModel].GB } else { "its size depends on the model" }
# Before the long downloads: a shared Ollama that doesn't run stops the install here.
$sharedModels = if ($Shared) { @(Get-SharedModels) } else { @() }
New-Item -ItemType Directory -Force -Path $ServerDir, (Join-Path $ServerDir "logs") | Out-Null
$Downloads = Join-Path $InstallDir "downloads"

# A running server holds its files: stop it while updating.
$task = if (-not $NoSystemChanges) { Get-ScheduledTask -TaskName $TaskName -ErrorAction SilentlyContinue }
if ($task) {
    $oldDir = "$($task.Actions[0].WorkingDirectory)".TrimEnd("\")
    if ($oldDir -and $oldDir -ne $ServerDir) {
        Write-Warn "The server was installed in $(Split-Path -Parent $oldDir): this makes a separate install, without its keys."
        Write-Warn "To update that one instead, run Install.bat -InstallDir `"$(Split-Path -Parent $oldDir)`""
    }
    Write-Note "Stopping the running server to update it."
    Stop-ScheduledTask -TaskName $TaskName -ErrorAction SilentlyContinue
    # Ending the task can leave its server running, holding the port with the old settings. Forge and Ollama stay up.
    Get-CimInstance Win32_Process -Filter "Name='python.exe'" |
        Where-Object { $_.CommandLine -match 'generation_server\.py(\s+server_config(\.local)?\.json)?\s*$' } |
        ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }
    # Except those of another install folder: this server would use them, with their models and settings.
    if ($oldDir -and $oldDir -ne $ServerDir) {
        $oldRoot = Split-Path -Parent $oldDir
        Get-CimInstance Win32_Process | Where-Object { $_.ExecutablePath -and (
            $_.ExecutablePath.StartsWith("$oldRoot\forge\", [StringComparison]::OrdinalIgnoreCase) -or
            $_.ExecutablePath.StartsWith("$oldRoot\ollama\", [StringComparison]::OrdinalIgnoreCase)) } |
            ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }
    }
}

# ---------------------------------------------------------------- Models already here

Write-Step "Models"
$forgeHome = if ($ForgeFolder) { (Resolve-Folder $ForgeFolder) } else { Join-Path $InstallDir "forge" }
$ollamaHome = if ($OllamaFolder) { (Resolve-Folder $OllamaFolder) } else { Join-Path $InstallDir "ollama" }
$forgeModels = "webui\models\Stable-diffusion"
# A file of another size is incomplete, or another model under that name: it is replaced.
$wantImage = (Get-FileSize (Join-Path $forgeHome "$forgeModels\$ModelFile")) -ne $ModelCopies[0].Size
$wantStory = -not $Shared -and -not (Get-StoryModel (Join-Path $ollamaHome "models"))
if (-not $wantImage) { Write-Note "Image model: already installed." }
if ($Shared) {
    if ($sharedModels -contains $StoryModel) { Write-Note "Story model: $StoryModel is already in this computer's Ollama, nothing to download." }
    else { Write-Note "Story model: $StoryModel isn't in this computer's Ollama, will be downloaded ($storySize)." }
}
elseif (-not $wantStory) { Write-Note "Story model: already installed." }
$found = $null
if ($wantImage -or $wantStory) {
    $users = @(Get-ChildItem (Split-Path -Parent $env:USERPROFILE) -Directory -ErrorAction SilentlyContinue | ForEach-Object { $_.FullName })
    $stores = @($env:OLLAMA_MODELS) + @($users | ForEach-Object { "$_\.ollama\models" })
    $folders = @($users | ForEach-Object { "$_\Downloads"; "$_\.cache\huggingface\hub\models--stabilityai--sd-turbo\snapshots\*" })
    if ($env:HF_HOME) { $folders += "$env:HF_HOME\hub\models--stabilityai--sd-turbo\snapshots\*" }
    # An earlier install has the full model.
    $folders = @(Join-Path $forgeHome $forgeModels) + $folders
    if ($Source) {
        $stores = @(Join-Path $Source "ollama\models") + $stores
        $folders = @(Join-Path $Source "forge\$forgeModels") + $folders
    }
    $roots = @([IO.DriveInfo]::GetDrives() | Where-Object { $_.IsReady -and "$($_.DriveType)" -in @("Fixed", "Removable") } |
        ForEach-Object { $_.RootDirectory.FullName })
    $found = Find-Models $wantImage $wantStory $roots $stores $folders $SearchMinutes
    if ($wantImage) {
        if ($found.Image) { Write-Note "Image model: found at $($found.Image)" }
        else { Write-Note "Image model: not found, will be downloaded (5 GB)." }
    }
    if ($wantStory) {
        if ($found.Story) { Write-Note "Story model: found in $($found.Story.Store)" }
        else { Write-Note "Story model: not found, will be downloaded ($storySize)." }
    }
    if (-not $found.Complete) { Write-Note "Stopped looking after $SearchMinutes min (-SearchMinutes gives it longer)." }
}

# ---------------------------------------------------------------- Forge

Write-Step "Forge (images)"
if ($ForgeFolder) {
    $Forge = Resolve-Folder $ForgeFolder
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
        $sevenZip = Join-Path $env:ProgramFiles "7-Zip\7z.exe"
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
        $text = $text -replace "(?m)^set COMMANDLINE_ARGS=([^\r\n]*)", 'set COMMANDLINE_ARGS=$1 --api'
        [IO.File]::WriteAllText($userBat, $text)
        Write-Note "Turned on Forge's API."
    }
}
# The Forge package of August 2024 takes every Stable Diffusion 2 model for a "v-prediction" one; SD-Turbo is an
# "epsilon" one, and its pictures come out as a brown haze. Later versions (prediction_types in loader.py) look at the model.
$scheduler = Join-Path $Forge "webui\backend\huggingface\stabilityai\stable-diffusion-2-1\scheduler\scheduler_config.json"
$loader = Join-Path $Forge "webui\backend\loader.py"
if ((Test-Path $scheduler) -and (Test-Path $loader) -and -not (Select-String -Path $loader -Pattern "prediction_type" -Quiet)) {
    $text = [IO.File]::ReadAllText($scheduler)
    $fixed = $text -replace '("prediction_type"\s*:\s*)"v_prediction"', '$1"epsilon"'
    if ($fixed -ne $text) {
        [IO.File]::WriteAllText($scheduler, $fixed)
        Write-Note "Set Forge up for SD-Turbo (restart Forge if it is running)."
    }
}
$models = Join-Path $Forge "webui\models\Stable-diffusion"
New-Item -ItemType Directory -Force -Path $models | Out-Null
if ((Get-FileSize (Join-Path $models $ModelFile)) -ne $ModelCopies[0].Size) {
    if ($found -and $found.Image -and (Split-Path -Leaf $found.Image) -eq $ModelFile) {
        Write-Note "Copying the image model (3 GB)"
        Copy-Whole $found.Image (Join-Path $models $ModelFile)
    }
    else {
        $downloaded = $null
        if ($found -and $found.Image) { $full = $found.Image }
        else {
            Write-Note "Image model (5 GB; SD-Turbo, Stability AI non-commercial licence)"
            $full = $downloaded = Join-Path $Downloads $FullModelFile
            Get-File $ModelUrl $full
            if (-not (Test-Sha256 $full $ModelCopies[1].Sha256)) {
                Remove-Item -Force $full
                throw "The downloaded image model is damaged or isn't the expected one: run the installer again."
            }
        }
        Write-Note "Making its half-size copy (up to a few minutes)"
        $halve = Join-Path $Here "halve_model.py"
        if (-not (Test-Path $halve)) { $halve = Join-Path $Here "..\halve_model.py" }
        & (Join-Path $Forge "system\python\python.exe") $halve $full (Join-Path $models $ModelFile)
        if ($LASTEXITCODE -ne 0) { throw "Couldn't make the half-size copy of $full" }
        if ($downloaded) { Remove-Item -Force $downloaded }
    }
}
Set-RepositoryOwner (Join-Path $Forge "webui")
Write-Note "Model: $ModelFile"

# ---------------------------------------------------------------- Ollama

Write-Step "Ollama (stories)"
if ($Shared) {
    # Nothing is installed there: the server only talks to it.
    $Ollama = Join-Path $InstallDir "ollama"
    Write-Note "Using the Ollama already on this computer, port $SharedOllamaPort."
}
elseif ($OllamaFolder) {
    $Ollama = Resolve-Folder $OllamaFolder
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
$store = Join-Path $Ollama "models"
if ($Shared) {
    if ($sharedModels -notcontains $StoryModel) {
        Write-Note "Downloading the story model $StoryModel ($storySize)"
        Install-SharedModel
    }
}
elseif (-not (Get-StoryModel $store)) {
    if ($found -and $found.Story) {
        Write-Note "Copying the story model ($storySize) from $($found.Story.Store)"
        $good = $true
        foreach ($file in $found.Story.Files) {
            if (-not (Test-Sha256 $file.Path $file.Sha256)) { $good = $false; break }
            Copy-Whole $file.Path (Join-Path $store ("blobs\" + (Split-Path -Leaf $file.Path)))
        }
        if ($good) {
            Copy-Whole $found.Story.Manifest (Join-Path $store ("manifests\registry.ollama.ai\library\" + ($StoryModel -replace ":", "\")))
        }
        else { Write-Warn "That copy is damaged: downloading the model instead." }
    }
    $env:OLLAMA_MODELS = $store
    $env:OLLAMA_HOST = "127.0.0.1:11436"
    $serve = Start-Process -FilePath (Join-Path $Ollama "ollama.exe") -ArgumentList "serve" -PassThru -WindowStyle Hidden
    try {
        Start-Sleep -Seconds 3
        # Does Ollama itself see the copied model? If not, "pull" gets only what is missing.
        $listed = $false
        if (Get-StoryModel $store) {
            $listed = [bool](& (Join-Path $Ollama "ollama.exe") list | Where-Object { "$_".StartsWith("$StoryModel ") })
        }
        if (-not $listed) {
            Write-Note "Downloading the story model $StoryModel ($storySize)"
            & (Join-Path $Ollama "ollama.exe") pull $StoryModel
            if ($LASTEXITCODE -ne 0) { throw "Couldn't download $StoryModel" }
        }
    }
    finally {
        Stop-Process -Id $serve.Id -Force -ErrorAction SilentlyContinue
    }
}
Write-Note "Model: $StoryModel"

# ---------------------------------------------------------------- The server

Write-Step "Generation server"
if ($InProject) { Write-Note "Using the project's server: $ServerDir" }
else {
    foreach ($file in @("generation_server.py", "halve_model.py", "start_server.bat")) {
        $from = Join-Path $Here $file
        if (-not (Test-Path $from)) { $from = Join-Path $Here "..\$file" }
        Copy-Item -Force $from $ServerDir
    }
    Copy-Item -Force (Join-Path $Here "New-PlayerKey.ps1") $ServerDir
}

if ($BehindProxy) { Write-Note "Listening on this computer only, in HTTP: a web server here passes the players on." }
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
    host                    = $(if ($BehindProxy) { "127.0.0.1" } else { "0.0.0.0" })
    port                    = $Port
    keys                    = $keys
    tls                     = [ordered]@{ cert = "cert.pem"; key = "key.pem" }
    start_backends          = $true
    backend_startup_seconds = 900
    request_timeout_seconds = 1800
    forge                   = [ordered]@{ folder = (Get-RelativeOrFull $Forge); checkpoint = $ModelFile }
    ollama                  = [ordered]@{ folder = (Get-RelativeOrFull $Ollama); model = $StoryModel }
}
if ($Shared) {
    $newConfig.ollama["port"] = $SharedOllamaPort
    $newConfig.ollama["start"] = $false
}
# These go with whose Ollama it is: not kept when that changes.
$ollamaOnly = if ($Shared -ne $wasShared) { @("port", "start", "context_tokens", "run_on_cpu") } else { @() }
if ($BehindProxy) { $newConfig["tls"] = $null }
# Settings changed by hand are kept (limits, GPU reserve, sampler...).
if ($config) {
    foreach ($name in @("limits", "web_origins", "request_timeout_seconds", "backend_startup_seconds")) {
        if ($config.PSObject.Properties[$name]) { $newConfig[$name] = $config.$name }
    }
    foreach ($section in @("forge", "ollama")) {
        if ($config.PSObject.Properties[$section]) {
            foreach ($p in $config.$section.PSObject.Properties) {
                if ($section -eq "ollama" -and $ollamaOnly -contains $p.Name) { continue }
                if ($p.Name -ne "folder" -and -not $newConfig[$section].Contains($p.Name)) { $newConfig[$section][$p.Name] = $p.Value }
            }
        }
    }
}
# Where the stories run: as asked, else as already set, else from the card's memory.
if ($StoriesOn -ne "Auto") { $newConfig.ollama["run_on_cpu"] = ($StoriesOn -eq "CPU") }
elseif (-not $newConfig.ollama.Contains("run_on_cpu")) {
    # A shared Ollama decides by itself: asking for the processor would load the model a second time.
    $newConfig.ollama["run_on_cpu"] = -not $Shared -and (Test-StoriesOnCpu $gpu)
}
# Ollama only shares a loaded model between programs that ask for the same length of text.
if ($Shared -and -not $newConfig.ollama.Contains("context_tokens")) { $newConfig.ollama["context_tokens"] = 8192 }
if ($gpu) { Write-Note "Pictures: on the GPU." } else { Write-Warn "Pictures: no NVIDIA GPU to make them on." }
if ($newConfig.ollama["run_on_cpu"]) { Write-Note "Stories: on the processor (-StoriesOn GPU to change it)." }
else { Write-Note "Stories: on the GPU (-StoriesOn CPU to change it)." }
[IO.File]::WriteAllText($configPath, ($newConfig | ConvertTo-Json -Depth 6))
foreach ($secret in @($configPath, (Join-Path $ServerDir "key.pem"))) { Protect-File $secret }
Write-Note "Settings: $configPath"

# ---------------------------------------------------------------- Firewall and scheduled task

# Relative to the server's folder (the script goes there first) when Forge is inside the install.
$python = (Get-RelativeOrFull $Forge) + "\system\python\python.exe"
if (-not $NoSystemChanges) {
    Write-Step "Firewall and scheduled task"
    Get-NetFirewallRule -DisplayName $FirewallRule -ErrorAction SilentlyContinue | Remove-NetFirewallRule
    if (-not $BehindProxy) {
        New-NetFirewallRule -DisplayName $FirewallRule -Direction Inbound -Action Allow -Protocol TCP -LocalPort $Port `
            -Profile Any -Description "Players of ImmortalClerk reach the generation server (HTTPS, key required)." | Out-Null
        Write-Note "Opened TCP port $Port in Windows Firewall."
    }

    $run = Join-Path $ServerDir "run_server_task.cmd"
    $lines = @(
        "@echo off",
        "rem Started by the '$TaskName' task: runs the server, its output in logs\server.log.",
        "cd /d `"%~dp0`"",
        "set NoDefaultCurrentDirectoryInExePath=",
        "`"$python`" -u generation_server.py $configName >> logs\server.log 2>&1"
    )
    [IO.File]::WriteAllText($run, ($lines -join "`r`n") + "`r`n")

    Unregister-ScheduledTask -TaskName $TaskName -Confirm:$false -ErrorAction SilentlyContinue
    $action = New-ScheduledTaskAction -Execute "cmd.exe" -Argument "/c `"$run`"" -WorkingDirectory $ServerDir
    $settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -StartWhenAvailable `
        -RestartCount 999 -RestartInterval (New-TimeSpan -Minutes 1) -ExecutionTimeLimit ([TimeSpan]::Zero) -MultipleInstances IgnoreNew
    $task = @{ TaskName = $TaskName; Action = $action; Settings = $settings
        Description = "ImmortalClerk generation server (images and stories for the game), port $Port." }
    if ($AtStartup) {
        $task.Trigger = New-ScheduledTaskTrigger -AtStartup
        $task.Principal = New-ScheduledTaskPrincipal -UserId "SYSTEM" -LogonType ServiceAccount -RunLevel Highest
        Write-Note "The server starts with Windows, even when nobody is logged on."
        if ($Shared) { Write-Warn "This computer's Ollama usually starts when you log on: no stories until then." }
    }
    else {
        $user = [Security.Principal.WindowsIdentity]::GetCurrent().Name
        $task.Principal = New-ScheduledTaskPrincipal -UserId $user -LogonType Interactive -RunLevel Limited
        Write-Note "The server doesn't start with Windows. To start it: Start-ScheduledTask -TaskName `"$TaskName`""
    }
    Register-ScheduledTask @task | Out-Null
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
$keyScript = if ($InProject) { "Server\Installer\New-PlayerKey.ps1" } else { "Server\New-PlayerKey.ps1" }
$out += "  3. Add a player: run $keyScript (then restart the server)."
$out += ""
$out += "Logs: $ServerDir\logs\server.log"
if ($BehindProxy) {
    $out = @("ImmortalClerk generation server", "===============================", "",
        "The server listens on this computer only: http://127.0.0.1:$Port",
        "Players use the HTTPS address of the web server or tunnel in front of it, with no certificate fingerprint.",
        "Keep this file private: anyone with a key can use this computer's GPU.", "")
    for ($i = 0; $i -lt $keys.Count; $i++) { $out += "Player $($i + 1) key: $($keys[$i])" }
    $out += "", "Logs: $ServerDir\logs\server.log"
}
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
