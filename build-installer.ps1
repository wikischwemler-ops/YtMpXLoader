# Baut den Installer von YT MPx Loader: setup\YT-MPx-Loader-Setup-<Version>.exe
# und dazu den MCP-Server: setup\YtMpXLoader-MCP-<Version>.zip und setup\SHA256SUMS.txt
# Voraussetzungen: .NET SDK 8+, Inno Setup 6, yt-dlp.exe und ffmpeg.exe im Ordner externals\
$ErrorActionPreference = 'Stop'

$project = Join-Path $PSScriptRoot 'YtMp3Loader.csproj'
$publishFolder = Join-Path $PSScriptRoot 'publish'
$externalsSource = Join-Path $PSScriptRoot 'externals'
$thirdParty = Join-Path $PSScriptRoot 'packaging\third-party'
$installerScript = Join-Path $PSScriptRoot 'packaging\YtMp3Loader.iss'
$isccCandidates = @(
    (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe'),
    (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe'),
    (Join-Path $env:ProgramFiles 'Inno Setup 6\ISCC.exe')
)
$iscc = $isccCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) {
    throw 'Inno Setup 6 wurde nicht gefunden (ISCC.exe).'
}

foreach ($tool in 'yt-dlp.exe', 'ffmpeg.exe') {
    if (-not (Test-Path (Join-Path $externalsSource $tool))) {
        throw "$tool fehlt in $externalsSource - bitte herunterladen und dort ablegen."
    }
}

$version = ([xml](Get-Content $project)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
if (-not $version) { throw 'Version in YtMp3Loader.csproj nicht gefunden.' }

if (Test-Path $publishFolder) { Remove-Item $publishFolder -Recurse -Force }
dotnet restore $project -r win-x64
if ($LASTEXITCODE -ne 0) { throw 'dotnet restore fehlgeschlagen.' }
dotnet publish $project -c Release -r win-x64 --self-contained true --no-restore -o $publishFolder
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish fehlgeschlagen.' }

$externalsTarget = Join-Path $publishFolder 'externals'
New-Item -ItemType Directory -Force -Path $externalsTarget | Out-Null
Copy-Item (Join-Path $externalsSource 'yt-dlp.exe'), (Join-Path $externalsSource 'ffmpeg.exe') $externalsTarget
Copy-Item (Join-Path $thirdParty '*') $externalsTarget

if (-not (Test-Path (Join-Path $PSScriptRoot 'packaging\howto\frame-039.bmp'))) {
    python (Join-Path $PSScriptRoot 'packaging\make_graphics.py')
    if ($LASTEXITCODE -ne 0) { throw 'Grafiken nicht erzeugt (Python mit Pillow nötig).' }
}

& $iscc "/DAppVersion=$version" $installerScript
if ($LASTEXITCODE -ne 0) { throw 'Inno Setup fehlgeschlagen.' }

# MCP-Server: gehört an jedes Release
$setupFolder = Join-Path $PSScriptRoot 'setup'
$mcpZip = Join-Path $setupFolder "YtMpXLoader-MCP-$version.zip"
git -C $PSScriptRoot archive --format=zip --prefix=YtMpXLoader-MCP/ -o $mcpZip HEAD mcp README.md LICENSE
if ($LASTEXITCODE -ne 0) { throw 'git archive fehlgeschlagen.' }
$sums = "YT-MPx-Loader-Setup-$version.exe", "YtMpXLoader-MCP-$version.zip" | ForEach-Object {
    "$((Get-FileHash (Join-Path $setupFolder $_) -Algorithm SHA256).Hash.ToLower())  $_`n"
}
[IO.File]::WriteAllText((Join-Path $setupFolder 'SHA256SUMS.txt'), -join $sums)

Write-Host "Installer erstellt: $(Join-Path $PSScriptRoot "setup\YT-MPx-Loader-Setup-$version.exe")"
