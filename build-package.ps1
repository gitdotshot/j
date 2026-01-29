<#
PowerShell packaging script.
Run from solution root as Administrator.
Requires: git, dotnet SDK, Inno Setup (iscc.exe) in PATH.
#>

param(
    [string]$Runtime = "win-x64",
    [string]$Configuration = "Release",
    [string]$FlagsRepo = "https://github.com/lipis/flag-icons.git",
    [string]$TempDir = "$env:TEMP\flags-temp",
    [string]$ProjectRoot = (Get-Location).Path,
    [string]$PublishDirRelative = "publish"
)

Set-StrictMode -Version Latest

$PublishDir = Join-Path $ProjectRoot $PublishDirRelative
$AssetsFlags = Join-Path $ProjectRoot "Assets\Flags"
$AssetsFonts = Join-Path $ProjectRoot "Assets\Fonts"
$AssetsGeo = Join-Path $ProjectRoot "Assets\GeoIP"
$NpackInstallerSrc = Join-Path $ProjectRoot "thirdparty\npcap\pcap-setup.exe"
$InnoCompiler = "iscc.exe"
$InstallerIss = Join-Path $ProjectRoot "installer.iss"

function Check-Command($cmd) {
    $p = Get-Command $cmd -ErrorAction SilentlyContinue
    if (-not $p) {
        Write-Error "Required command '$cmd' not found in PATH. Install it before running this script."
        exit 1
    }
}

# Validate prerequisites
Check-Command git
Check-Command dotnet
Check-Command $InnoCompiler

# Ensure asset folders exist
New-Item -Path $AssetsFlags -ItemType Directory -Force | Out-Null
New-Item -Path $AssetsFonts -ItemType Directory -Force | Out-Null
New-Item -Path $AssetsGeo -ItemType Directory -Force | Out-Null

# 1) Clone flags repo to temp and copy any 2-letter PNGs
if (Test-Path $TempDir) { Remove-Item $TempDir -Recurse -Force }
git clone --depth 1 $FlagsRepo $TempDir
if ($LASTEXITCODE -ne 0) {
    Write-Error "Failed to clone flags repo: $FlagsRepo"
    exit 1
}

Write-Host "Searching for PNG flag files (2-letter basenames)..."
$pngs = Get-ChildItem -Path $TempDir -Recurse -Filter *.png -ErrorAction SilentlyContinue
foreach ($p in $pngs) {
    $base = [System.IO.Path]::GetFileNameWithoutExtension($p.Name)
    if ($base.Length -eq 2) {
        $dest = Join-Path $AssetsFlags ($base.ToLower() + ".png")
        Copy-Item -Path $p.FullName -Destination $dest -Force
    }
}

# If no PNGs found, attempt to create placeholder empty files for at least common codes (optional)
if ((Get-ChildItem -Path $AssetsFlags -Filter *.png -Recurse | Measure-Object).Count -eq 0) {
    Write-Warning "No flag PNGs found in cloned repo. Ensure the repo contains PNGs named with ISO2 codes, or place PNGs in $AssetsFlags manually."
}

# 2) Ensure required license-controlled files exist and copy to Assets if user already placed them
$expectedFont = Join-Path $AssetsFonts "AniMe Vision - MB_EN Regular.ttf"
if (-not (Test-Path $expectedFont)) {
    Write-Warning "Font not found at $expectedFont. Place your licensed TTF there before packaging. Script will continue but installer will not include the font."
}

$expectedCountry = Join-Path $AssetsGeo "GeoLite2-Country.mmdb"
$expectedCity = Join-Path $AssetsGeo "GeoLite2-City.mmdb"
if (-not (Test-Path $expectedCountry -PathType Leaf)) { Write-Warning "GeoLite2 Country DB not found at $expectedCountry." }
if (-not (Test-Path $expectedCity -PathType Leaf))   { Write-Warning "GeoLite2 City DB not found at $expectedCity." }

# 3) dotnet publish
Write-Host "Publishing .NET app to $PublishDir (runtime: $Runtime, config: $Configuration)..."
if (Test-Path $PublishDir) { Remove-Item $PublishDir -Recurse -Force }
dotnet publish -c $Configuration -r $Runtime --self-contained true -o $PublishDir
if ($LASTEXITCODE -ne 0) {
    Write-Error "dotnet publish failed."
    exit 1
}

# 4) Copy Assets into publish output
Write-Host "Copying assets into publish folder..."
$publishAssetsFlags = Join-Path $PublishDir "Assets\Flags"
$publishAssetsFonts = Join-Path $PublishDir "Assets\Fonts"
$publishAssetsGeo = Join-Path $PublishDir "Assets\GeoIP"

Copy-Item -Path $AssetsFlags -Destination $publishAssetsFlags -Recurse -Force
if (Test-Path $expectedFont) { Copy-Item -Path $expectedFont -Destination $publishAssetsFonts -Force }
if (Test-Path $expectedCountry) { Copy-Item -Path $expectedCountry -Destination $publishAssetsGeo -Force }
if (Test-Path $expectedCity) { Copy-Item -Path $expectedCity -Destination $publishAssetsGeo -Force }

# 5) Copy Npcap installer into publish folder for bundling
if (Test-Path $NpackInstallerSrc) {
    $destNpack = Join-Path $PublishDir "thirdparty\npcap"
    New-Item -Path $destNpack -ItemType Directory -Force | Out-Null
    Copy-Item -Path $NpackInstallerSrc -Destination (Join-Path $destNpack "pcap-setup.exe") -Force
} else {
    Write-Warning "Npcap installer not found at $NpackInstallerSrc. Place it there if you want it bundled and the Inno script will run it."
}

# 6) Run Inno Setup to compile installer.iss
if (-not (Test-Path $InstallerIss)) {
    Write-Error "Inno Setup script 'installer.iss' not found at $InstallerIss. Create it (see provided installer.iss) and re-run this script."
    exit 1
}

Write-Host "Compiling Inno Setup script..."
& $InnoCompiler $InstallerIss
if ($LASTEXITCODE -ne 0) {
    Write-Error "Inno Setup compiler failed. Ensure iscc.exe is in PATH and installer.iss is valid."
    exit 1
}

Write-Host "Packaging complete. Check Inno Setup output for the final installer EXE."
Write-Host "Publish folder: $PublishDir"