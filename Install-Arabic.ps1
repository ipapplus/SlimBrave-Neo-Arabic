$ErrorActionPreference = "Stop"

$repo = $PSScriptRoot
$workspace = Split-Path -Parent $repo
$package = Join-Path $workspace "Output\SlimBraveNeoArabic"
$exe = Join-Path $package "SlimBraveNeo-Arabic.exe"
$installRoot = Join-Path $env:LOCALAPPDATA "Programs\SlimBraveNeo"
if (-not (Test-Path -LiteralPath $exe)) {
    throw "Build the application first. Missing executable: $exe"
}

New-Item -ItemType Directory -Path $installRoot -Force | Out-Null
Copy-Item -LiteralPath $exe -Destination (Join-Path $installRoot "SlimBraveNeo-Arabic.exe") -Force
Copy-Item -LiteralPath (Join-Path $package "SlimBraveNeoArabic-Source.zip") -Destination (Join-Path $installRoot "SlimBraveNeoArabic-Source.zip") -Force
Copy-Item -LiteralPath (Join-Path $repo "LICENSE") -Destination (Join-Path $installRoot "LICENSE-GPL-3.0.txt") -Force
Copy-Item -LiteralPath (Join-Path $repo "ATTRIBUTION.md") -Destination (Join-Path $installRoot "ATTRIBUTION.md") -Force

$target = Join-Path $installRoot "SlimBraveNeo-Arabic.exe"
$shell = New-Object -ComObject WScript.Shell
$shortcutPaths = @(
    (Join-Path ([Environment]::GetFolderPath("Programs")) "SlimBrave Neo Arabic.lnk"),
    (Join-Path ([Environment]::GetFolderPath("DesktopDirectory")) "SlimBrave Neo Arabic.lnk")
)
foreach ($shortcutPath in $shortcutPaths) {
    $shortcut = $shell.CreateShortcut($shortcutPath)
    $shortcut.TargetPath = $target
    $shortcut.WorkingDirectory = $installRoot
    $shortcut.Description = "SlimBrave Neo Arabic"
    $shortcut.IconLocation = "$target,0"
    $shortcut.Save()
}

Write-Host "Installed: $target"
Write-Host "Start Menu: $($shortcutPaths[0])"
Write-Host "Desktop: $($shortcutPaths[1])"
