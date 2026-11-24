$ErrorActionPreference = 'Stop'

$project = Join-Path $PSScriptRoot 'YtMp3Loader.csproj'
$publishFolder = Join-Path $PSScriptRoot 'publish'
$setupFolder = Join-Path $PSScriptRoot 'setup'
$installerScript = Join-Path $PSScriptRoot 'YtMp3Loader.iss'
$isccCandidates = @(
    (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe'),
    (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe'),
    (Join-Path $env:ProgramFiles 'Inno Setup 6\ISCC.exe')
)
$iscc = $isccCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1

if (-not (Test-Path $iscc)) {
    throw "Inno Setup wurde nicht gefunden: $iscc"
}

dotnet publish $project -c Release -r win-x64 --self-contained true --no-restore -o $publishFolder
New-Item -ItemType Directory -Force -Path $setupFolder | Out-Null
& $iscc $installerScript

Write-Host "Installer erstellt: $setupFolder\setup.exe"
