$ErrorActionPreference = 'Stop'

$appDir = "$PSScriptRoot\publish\app"
if (Test-Path $appDir) { Remove-Item $appDir -Recurse -Force }

# Publish the whole app folder, not a single file: WinUI needs resources.pri
# and the .xbf files next to the exe, and single-file bundling leaves them out.
dotnet publish "$PSScriptRoot\SlimBraveNeo\SlimBraveNeo.csproj" -c Release -r win-x64 --self-contained false -p:Platform=x64 -p:PublishSingleFile=false -o $appDir
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit code $LASTEXITCODE" }

foreach ($required in 'SlimBraveNeo.exe', 'resources.pri', 'App.xbf', 'MainWindow.xbf', 'Data\policies.json', 'Assets\SlimBraveNeo.ico') {
    if (-not (Test-Path (Join-Path $appDir $required))) {
        throw "Published app is missing $required; the app would not start."
    }
}

# Pack every published file into one archive the launcher embeds and extracts:
# magic, file count, then per file a UTF-8 relative path, its size, and its bytes.
$packPath = "$PSScriptRoot\publish\app.pack"
$files = Get-ChildItem $appDir -Recurse -File | Where-Object Extension -ne '.pdb' | Sort-Object FullName
$stream = [System.IO.File]::Create($packPath)
$writer = [System.IO.BinaryWriter]::new($stream)
try {
    $writer.Write([System.Text.Encoding]::ASCII.GetBytes('SBNPACK1'))
    $writer.Write([uint32]$files.Count)
    foreach ($file in $files) {
        $relative = $file.FullName.Substring($appDir.Length + 1).Replace('\', '/')
        $pathBytes = [System.Text.Encoding]::UTF8.GetBytes($relative)
        $writer.Write([uint32]$pathBytes.Length)
        $writer.Write([uint64]$file.Length)
        $writer.Write($pathBytes)
        $writer.Write([System.IO.File]::ReadAllBytes($file.FullName))
    }
} finally {
    $writer.Dispose()
    $stream.Dispose()
}
Write-Output "Packed $($files.Count) app files into $packPath"

$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
$vs = & $vswhere -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
if (-not $vs) { throw "Visual Studio C++ tools not found; the launcher needs them to build." }
$vcvars = Join-Path $vs "VC\Auxiliary\Build\vcvars64.bat"
New-Item -ItemType Directory -Force "$PSScriptRoot\publish\win-x64" | Out-Null
cmd /c "`"$vcvars`" >nul && rc /nologo /fo `"$PSScriptRoot\publish\launcher.res`" `"$PSScriptRoot\Launcher\launcher.rc`" && cl /nologo /O1 /MT /EHsc /DUNICODE /D_UNICODE /Fe:`"$PSScriptRoot\publish\win-x64\SlimBraveNeo.exe`" `"$PSScriptRoot\Launcher\launcher.cpp`" `"$PSScriptRoot\publish\launcher.res`" /link /SUBSYSTEM:WINDOWS user32.lib advapi32.lib shell32.lib wininet.lib"
if ($LASTEXITCODE -ne 0) { throw "launcher build failed with exit code $LASTEXITCODE" }

$size = [math]::Round((Get-Item "$PSScriptRoot\publish\win-x64\SlimBraveNeo.exe").Length / 1MB, 1)
Write-Output "Done: $PSScriptRoot\publish\win-x64\SlimBraveNeo.exe ($size MB)"
