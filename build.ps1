param(
    [string]$BveExDir = $env:BVEEX_DIR,
    [string]$Bve6Dir = $env:BVE6_DIR,
    [switch]$Install,
    [switch]$ResetIni,
    [switch]$NoZip
)

# Build, package and optionally install BveEx.RearDrawDistance.
# Usage:
#   .\build.ps1 -BveExDir '<BveEX directory>' -Bve6Dir '<BVE6 directory>'
#   .\build.ps1 -Install
#   BVEEX_DIR / BVE6_DIR environment variables can be used instead of the parameters.

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$project = Join-Path $root 'src\BveEx.RearDrawDistance.csproj'
$dist = Join-Path $root 'dist'
$release = Join-Path $root 'release'
$version = '1.1.0'
$dllName = 'BveEx.RearDrawDistance.dll'
$iniName = 'BveEx.RearDrawDistance.ini'

$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_NOLOGO = '1'

if (-not $BveExDir) {
    $BveExDir = Join-Path ([Environment]::GetFolderPath('CommonDocuments')) 'BveEx\2.0'
}
if (-not $Bve6Dir) {
    $Bve6Dir = Join-Path $env:ProgramFiles 'mackoy\BveTs6'
}

if (-not (Test-Path (Join-Path $BveExDir 'BveEx.PluginHost.dll'))) {
    throw "BveEx.PluginHost.dll was not found under BveExDir: $BveExDir"
}
if (-not (Test-Path (Join-Path $BveExDir 'BveTypes.dll'))) {
    throw "BveTypes.dll was not found under BveExDir: $BveExDir"
}
if (-not (Test-Path (Join-Path $Bve6Dir 'Mackoy.XmlInterfaces.dll'))) {
    throw "Mackoy.XmlInterfaces.dll was not found under Bve6Dir: $Bve6Dir"
}

Write-Host "Building $dllName ..."
& dotnet build $project -c Release --nologo "-p:BveExDir=$BveExDir" "-p:Bve6Dir=$Bve6Dir"
if ($LASTEXITCODE -ne 0) { throw "dotnet build failed with exit code $LASTEXITCODE" }

$builtDll = Join-Path $root "src\bin\Release\net48\$dllName"
if (-not (Test-Path $builtDll)) { throw "Build output was not found: $builtDll" }

New-Item -ItemType Directory -Force -Path $dist | Out-Null
Copy-Item $builtDll (Join-Path $dist $dllName) -Force
Copy-Item (Join-Path $root $iniName) (Join-Path $dist $iniName) -Force
Copy-Item (Join-Path $root 'README.md') (Join-Path $dist 'README.md') -Force
Copy-Item (Join-Path $root 'LICENSE') (Join-Path $dist 'LICENSE') -Force
Copy-Item (Join-Path $root 'AUTHORS') (Join-Path $dist 'AUTHORS') -Force
Write-Host "Dist files written to: $dist"

if (-not $NoZip) {
    $stage = Join-Path $release 'stage'
    if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
    New-Item -ItemType Directory -Force -Path $stage | Out-Null
    Copy-Item (Join-Path $dist '*') $stage -Force
    Copy-Item (Join-Path $root 'docs') (Join-Path $stage 'docs') -Recurse -Force
    $zip = Join-Path $release ("BveEx.RearDrawDistance-v$version.zip")
    if (Test-Path $zip) { Remove-Item $zip -Force }
    Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zip
    Remove-Item $stage -Recurse -Force
    Write-Host "Release archive written to: $zip"
}

if ($Install) {
    if (Get-Process -Name BveTs -ErrorAction SilentlyContinue) {
        throw 'BVE is running. Close BVE before installing.'
    }

    $extensions = Join-Path $BveExDir 'Extensions'
    if (-not (Test-Path $extensions)) { New-Item -ItemType Directory -Force -Path $extensions | Out-Null }

    Copy-Item (Join-Path $dist $dllName) (Join-Path $extensions $dllName) -Force
    $targetIni = Join-Path $extensions $iniName
    if ($ResetIni -or -not (Test-Path $targetIni)) {
        Copy-Item (Join-Path $dist $iniName) $targetIni -Force
        Write-Host "Installed default INI: $targetIni"
    }
    else {
        Write-Host "Kept existing INI: $targetIni (use -ResetIni to overwrite)"
    }

    Write-Host "Installed $dllName to: $extensions"
}
