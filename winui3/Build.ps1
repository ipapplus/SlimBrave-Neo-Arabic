$ErrorActionPreference = 'Stop'

dotnet publish "$PSScriptRoot\SlimBraveNeo\SlimBraveNeo.csproj" -c Release -r win-x64 --self-contained false -p:Platform=x64 -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:IncludeAllContentForSelfExtract=true -o "$PSScriptRoot\publish\app"
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit code $LASTEXITCODE" }

$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
$vs = & $vswhere -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
if (-not $vs) { throw "Visual Studio C++ tools not found; the launcher needs them to build." }
$vcvars = Join-Path $vs "VC\Auxiliary\Build\vcvars64.bat"
New-Item -ItemType Directory -Force "$PSScriptRoot\publish\win-x64" | Out-Null
cmd /c "`"$vcvars`" >nul && rc /nologo /fo `"$PSScriptRoot\publish\launcher.res`" `"$PSScriptRoot\Launcher\launcher.rc`" && cl /nologo /O1 /MT /EHsc /DUNICODE /D_UNICODE /Fe:`"$PSScriptRoot\publish\win-x64\SlimBraveNeo.exe`" `"$PSScriptRoot\Launcher\launcher.cpp`" `"$PSScriptRoot\publish\launcher.res`" /link /SUBSYSTEM:WINDOWS user32.lib advapi32.lib shell32.lib wininet.lib"
if ($LASTEXITCODE -ne 0) { throw "launcher build failed with exit code $LASTEXITCODE" }

$size = [math]::Round((Get-Item "$PSScriptRoot\publish\win-x64\SlimBraveNeo.exe").Length / 1MB, 1)
Write-Output "Done: $PSScriptRoot\publish\win-x64\SlimBraveNeo.exe ($size MB)"
