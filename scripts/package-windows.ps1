param(
    [string]$Version = "",
    [string]$Runtime = "win-x64",
    [switch]$RequireInstaller
)

$ErrorActionPreference = "Stop"

$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$RootDir = Split-Path -Parent $ScriptDir
$ProjectFile = Join-Path $RootDir "CampusMate\CampusMate.csproj"
$InstallerScript = Join-Path $ScriptDir "installer-windows.iss"
$ReleasesDir = Join-Path $RootDir "releases"

if ([string]::IsNullOrWhiteSpace($Version)) {
    [xml]$csproj = Get-Content $ProjectFile
    $Version = ($csproj.Project.PropertyGroup.Version | Where-Object { -not [string]::IsNullOrWhiteSpace($_) } | Select-Object -First 1)
    if ([string]::IsNullOrWhiteSpace($Version)) {
        $Version = "1.3.0"
    }
}

$AppVersion = $Version.Trim().TrimStart('v', 'V')
$CoreBase = ($AppVersion -split '-')[0]
$CoreParts = $CoreBase.Split('.')
$Major = if ($CoreParts.Length -ge 1 -and $CoreParts[0]) { [int]$CoreParts[0] } else { 1 }
$Minor = if ($CoreParts.Length -ge 2 -and $CoreParts[1]) { [int]$CoreParts[1] } else { 0 }
$Patch = if ($CoreParts.Length -ge 3 -and $CoreParts[2]) { [int]$CoreParts[2] } else { 0 }
$AssemblyCore = "$Major.$Minor.$Patch.0"

$PublishDir = Join-Path $ReleasesDir "publish-$Runtime"
$ZipArchive = Join-Path $ReleasesDir "CampusMate-$AppVersion-$Runtime.zip"
$SetupBaseName = "CampusMate-$AppVersion-$Runtime-setup"
$SetupExe = Join-Path $ReleasesDir "$SetupBaseName.exe"

Write-Host "==> Cleaning previous Windows release staging paths..."
Remove-Item -Path $PublishDir, $ZipArchive, $SetupExe -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Path $ReleasesDir -Force | Out-Null

Write-Host "==> Publishing CampusMate $AppVersion self-contained single-file Release build for $Runtime..."
& dotnet publish $ProjectFile `
    -c Release `
    -r $Runtime `
    --self-contained true `
    "-p:Version=$AppVersion" `
    "-p:AssemblyVersion=$AssemblyCore" `
    "-p:FileVersion=$AssemblyCore" `
    "-p:PublishSingleFile=true" `
    "-p:IncludeNativeLibrariesForSelfExtract=true" `
    "-p:DebugType=None" `
    "-p:DebugSymbols=false" `
    -o $PublishDir

if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE"
}

Write-Host "==> Stripping any accidental database, key, or symbol files from publish folder..."
Get-ChildItem -Path $PublishDir -Recurse -File | Where-Object {
    $_.Extension -in ".pdb", ".db", ".db-wal", ".db-shm", ".dbkey", ".keystore" -or
    $_.Name -like "*.secrets.json" -or $_.Name -like "*.prefs.json"
} | Remove-Item -Force

$ExePath = Join-Path $PublishDir "CampusMate.exe"
if (-not (Test-Path $ExePath)) {
    throw "Expected executable not found at $ExePath"
}

Write-Host "==> Creating portable ZIP archive ($ZipArchive)..."
Compress-Archive -Path "$PublishDir\*" -DestinationPath $ZipArchive -Force

$IsccCandidates = @(
    (Get-Command "ISCC.exe" -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Source -ErrorAction SilentlyContinue),
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
    "$env:ProgramFiles\Inno Setup 6\ISCC.exe",
    "$env:ChocolateyInstall\bin\ISCC.exe"
) | Where-Object { -not [string]::IsNullOrWhiteSpace($_) -and (Test-Path $_) }

$IsccPath = $IsccCandidates | Select-Object -First 1

if ($IsccPath) {
    Write-Host "==> Building Windows Setup installer ($SetupExe) via Inno Setup..."
    $ArchAllowed = if ($Runtime -eq "win-arm64") { "arm64" } else { "x64compatible" }
    & $IsccPath `
        "/DMyAppVersion=$AppVersion" `
        "/DMyAppArch=$ArchAllowed" `
        "/DMyOutputBaseFilename=$SetupBaseName" `
        "/DMyAppSourceDir=$PublishDir" `
        "/DMyOutputDir=$ReleasesDir" `
        "/DMyRepoRoot=$RootDir" `
        $InstallerScript

    if ($LASTEXITCODE -ne 0 -or -not (Test-Path $SetupExe)) {
        throw "Inno Setup compilation failed with exit code $LASTEXITCODE"
    }
}
elseif ($RequireInstaller) {
    throw "Inno Setup compiler (ISCC.exe) is required but was not found on this machine."
}
else {
    Write-Warning "ISCC.exe (Inno Setup 6) not found — skipped setup installer creation and kept portable ZIP."
}

Remove-Item -Path $PublishDir -Recurse -Force -ErrorAction SilentlyContinue

Write-Host "==> Windows packaged artifacts ready inside ${ReleasesDir}:"
Get-ChildItem -Path $ReleasesDir -Filter "CampusMate-$AppVersion-$Runtime*" | Format-Table Name, Length -AutoSize
