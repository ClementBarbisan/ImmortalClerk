<#
.SYNOPSIS
    Builds the generation server's installer package in Server\Installer\Output (apart from the game's builds).

.DESCRIPTION
    By default: a small package (ImmortalClerkServer-Installer.zip, a few KB) that downloads Forge, Ollama and
    their models on the server computer.
    With -WithComponents: also copies this project's forge and ollama folders next to the installer, and
    downloads the story model there if ollama doesn't have it (3.3 GB), for a computer without a fast
    connection; copy the whole folder there and run Install.bat.
#>
param([switch]$WithComponents)
$ErrorActionPreference = "Stop"
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$server = Split-Path -Parent $here
$project = Split-Path -Parent $server
$out = Join-Path $here "Output"
$package = Join-Path $out "ImmortalClerkServer-Installer"

# The server installs next to Install.bat by default: never delete an install made from the package folder.
if (Test-Path (Join-Path $package "ImmortalClerkServer")) {
    throw "A server is installed in $package\ImmortalClerkServer. Move the package folder elsewhere before building."
}
if (Test-Path $package) { Remove-Item -Recurse -Force $package }
New-Item -ItemType Directory -Force -Path $package | Out-Null
foreach ($file in @("Install.bat", "Install-Server.ps1", "Uninstall.bat", "Uninstall-Server.ps1", "New-PlayerKey.ps1", "README.txt")) {
    Copy-Item (Join-Path $here $file) $package
}
foreach ($file in @("generation_server.py", "halve_model.py", "start_server.bat")) {
    Copy-Item (Join-Path $server $file) $package
}
Copy-Item (Join-Path $project "Docs\GenerationServer.md") $package

$zip = Join-Path $out "ImmortalClerkServer-Installer.zip"
if (Test-Path $zip) { Remove-Item -Force $zip }
Compress-Archive -Path (Join-Path $package "*") -DestinationPath $zip
Write-Host "Installer: $zip"

if ($WithComponents) {
    foreach ($name in @("forge", "ollama")) {
        $from = Join-Path $project $name
        if (-not (Test-Path $from)) { throw "No $from to include." }
        Write-Host "Copying $name (large)..."
        # Forge's outputs, caches and temporary files aren't needed on the server.
        & robocopy.exe $from (Join-Path $package $name) /E /NFL /NDL /NJH /NJS /NP /R:1 /W:1 `
            /XD outputs tmp __pycache__ log | Out-Null
        if ($LASTEXITCODE -ge 8) { throw "Copy of $name failed ($LASTEXITCODE)." }
    }
    # The story model the installer uses, whatever this project's ollama folder has.
    if ([IO.File]::ReadAllText((Join-Path $here "Install-Server.ps1")) -notmatch '(?m)^\$DefaultStoryModel = "([^"]+)"') {
        throw "No default story model in Install-Server.ps1."
    }
    $storyModel = $Matches[1]
    $ollama = Join-Path $package "ollama\ollama.exe"
    $oldModels, $oldHost = $env:OLLAMA_MODELS, $env:OLLAMA_HOST
    $env:OLLAMA_MODELS = Join-Path $package "ollama\models"
    $env:OLLAMA_HOST = "127.0.0.1:11436"
    $serve = Start-Process -FilePath $ollama -ArgumentList "serve" -PassThru -WindowStyle Hidden
    try {
        Start-Sleep -Seconds 3
        Write-Host "Story model: $storyModel (only what is missing is downloaded)"
        & $ollama pull $storyModel
        if ($LASTEXITCODE -ne 0) { throw "Couldn't download $storyModel" }
    }
    finally {
        Stop-Process -Id $serve.Id -Force -ErrorAction SilentlyContinue
        $env:OLLAMA_MODELS, $env:OLLAMA_HOST = $oldModels, $oldHost
    }
    Write-Host "Offline package: $package (copy it to the server computer and run Install.bat)"
}
