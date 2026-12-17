$ErrorActionPreference = 'Stop'
dotnet publish "$PSScriptRoot\SlimBraveNeo\SlimBraveNeo.csproj" -c Release -r win-x64 --self-contained true -p:Platform=x64 -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:IncludeAllContentForSelfExtract=true -o "$PSScriptRoot\publish\win-x64"
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit code $LASTEXITCODE" }
Write-Output "Done: $PSScriptRoot\publish\win-x64\SlimBraveNeo.exe"
