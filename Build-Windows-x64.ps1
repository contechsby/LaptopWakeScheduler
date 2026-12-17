$ErrorActionPreference = "Stop"
$project = Join-Path $PSScriptRoot "LaptopWakeScheduler.csproj"

Write-Host "Publishing Laptop Wake Scheduler as self-contained Windows x64 EXE..."
dotnet publish $project -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true

$exe = Join-Path $PSScriptRoot "bin\Release\net8.0-windows\win-x64\publish\LaptopWakeScheduler.exe"
if (-not (Test-Path $exe)) {
    throw "Publish did not produce the expected EXE: $exe"
}

Write-Host ""
Write-Host "Build complete:"
Write-Host $exe
Write-Host "Copy this EXE to a Windows 10/11 x64 PC. .NET Runtime/SDK is not required on the destination PC."
