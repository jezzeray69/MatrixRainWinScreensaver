$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
dotnet publish .\MatrixRainVB.vbproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o .\publish
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
Copy-Item .\publish\MatrixRainVB.exe .\publish\MatrixRain.scr -Force
Write-Host "Screensaver: $PSScriptRoot\publish\MatrixRain.scr"
