$ErrorActionPreference = "Stop"

$repo = $PSScriptRoot
$workspace = Split-Path -Parent $repo
$output = Join-Path $workspace "Output\SlimBraveNeoArabic"
$publish = Join-Path $output "publish"
$project = Join-Path $repo "launcher\SlimBraveNeoArabic.csproj"
$sourceZip = Join-Path $output "SlimBraveNeoArabic-Source.zip"
$releaseExe = Join-Path $publish "SlimBraveNeo-Arabic.exe"
$finalExe = Join-Path $output "SlimBraveNeo-Arabic.exe"

New-Item -ItemType Directory -Path $publish -Force | Out-Null
dotnet publish $project --configuration Release --runtime win-x64 --self-contained true `
    --output $publish
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit code $LASTEXITCODE." }
if (-not (Test-Path -LiteralPath $releaseExe)) { throw "Published executable is missing." }
Copy-Item -LiteralPath $releaseExe -Destination $finalExe -Force

$bytes = [System.IO.File]::ReadAllBytes($finalExe)
$peOffset = [System.BitConverter]::ToInt32($bytes, 0x3c)
$machine = [System.BitConverter]::ToUInt16($bytes, $peOffset + 4)
$optionalHeader = $peOffset + 24
$subsystem = [System.BitConverter]::ToUInt16($bytes, $optionalHeader + 68)
if ($machine -ne 0x8664) { throw ("Expected x64 PE machine 0x8664; found 0x{0:x4}." -f $machine) }
if ($subsystem -ne 2) { throw ("Expected Windows GUI subsystem 2; found {0}." -f $subsystem) }

$sourcePaths = @(
    (Join-Path $repo "README.md"),
    (Join-Path $repo "LICENSE"),
    (Join-Path $repo "SECURITY.md"),
    (Join-Path $repo "AUDIT.md"),
    (Join-Path $repo ".gitignore"),
    (Join-Path $repo "ruff.toml"),
    (Join-Path $repo ".github\workflows\ci.yml"),
    (Join-Path $repo "assets\gui-screenshot.png"),
    (Join-Path $repo "assets\tui-screenshot.png"),
    (Join-Path $repo "SlimBrave.ps1"),
    (Join-Path $repo "slimbrave-linux.py"),
    (Join-Path $repo "slimbrave-mac.py"),
    (Join-Path $repo "Build-Arabic.ps1"),
    (Join-Path $repo "Install-Arabic.ps1"),
    (Join-Path $repo "ATTRIBUTION.md"),
    (Join-Path $repo "Localization\ar.json"),
    (Join-Path $repo "Localization\README.md"),
    (Join-Path $repo "launcher\Program.cs"),
    (Join-Path $repo "launcher\SlimBraveNeoArabic.csproj"),
    (Join-Path $repo "launcher\app.manifest"),
    (Join-Path $repo "launcher\assets\SlimBraveNeoArabic.ico")
)
foreach ($folderName in @("Presets", "tests")) {
    $sourcePaths += Get-ChildItem -LiteralPath (Join-Path $repo $folderName) -File -Recurse |
        Where-Object { $_.FullName -notmatch "\\(__pycache__|\.pytest_cache)\\" } |
        ForEach-Object { $_.FullName }
}
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
if (Test-Path -LiteralPath $sourceZip) { Remove-Item -LiteralPath $sourceZip -Force }
$archive = [System.IO.Compression.ZipFile]::Open($sourceZip, [System.IO.Compression.ZipArchiveMode]::Create)
$repoPrefix = $repo.TrimEnd('\') + '\'
try {
    foreach ($sourcePath in $sourcePaths) {
        $entryName = $sourcePath.Substring($repoPrefix.Length).Replace('\', '/')
        [void][System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
            $archive,
            $sourcePath,
            $entryName,
            [System.IO.Compression.CompressionLevel]::Optimal
        )
    }
} finally {
    $archive.Dispose()
}
$archiveCheck = [System.IO.Compression.ZipFile]::OpenRead($sourceZip)
try {
    $entryNames = @($archiveCheck.Entries | ForEach-Object FullName)
    $requiredEntries = @(
        "README.md", "LICENSE", "SECURITY.md", "AUDIT.md", ".gitignore", "ruff.toml",
        ".github/workflows/ci.yml", "assets/gui-screenshot.png", "assets/tui-screenshot.png", "SlimBrave.ps1",
        "Localization/ar.json", "Localization/README.md", "launcher/Program.cs",
        "launcher/SlimBraveNeoArabic.csproj", "tests/test_arabic_localization.py"
    )
    $missingEntries = @($requiredEntries | Where-Object { $_ -notin $entryNames })
    if ($missingEntries.Count -gt 0) {
        throw ("Source archive is missing entries: " + ($missingEntries -join ", "))
    }
} finally {
    $archiveCheck.Dispose()
}
Copy-Item -LiteralPath (Join-Path $repo "LICENSE") -Destination (Join-Path $output "LICENSE-GPL-3.0.txt") -Force
Copy-Item -LiteralPath (Join-Path $repo "ATTRIBUTION.md") -Destination (Join-Path $output "ATTRIBUTION.md") -Force

Write-Host "Built $finalExe"
Write-Host "Machine: 0x$('{0:x4}' -f $machine); subsystem: $subsystem"
Write-Host "Source package: $sourceZip"
