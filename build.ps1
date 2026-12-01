# Build script for CalmSight (uses the .NET Framework 4.x compiler shipped with Windows).
$ErrorActionPreference = "Stop"

$fw  = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$wpf = Join-Path $fw "WPF"
$csc = Join-Path $fw "csc.exe"

if (-not (Test-Path $csc)) { throw "csc.exe not found. Please install .NET Framework 4.x." }

$sources = Get-ChildItem -Path (Join-Path $PSScriptRoot "src") -Filter *.cs | ForEach-Object { $_.FullName }
$out = Join-Path $PSScriptRoot "CalmSight.exe"

& $csc /nologo /target:winexe /platform:anycpu /optimize+ /codepage:65001 /out:"$out" `
    /win32icon:"$PSScriptRoot\assets\icon-light.ico" `
    /r:"$wpf\PresentationFramework.dll" `
    /r:"$wpf\PresentationCore.dll" `
    /r:"$wpf\WindowsBase.dll" `
    /r:"$fw\System.Xaml.dll" `
    /r:"$fw\System.dll" `
    /r:"$fw\System.Core.dll" `
    $sources

if ($LASTEXITCODE -ne 0) { throw "Build failed (exit $LASTEXITCODE)" }
Write-Host "Built: $out"
