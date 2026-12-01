# CalmSight launcher.
# Compiles src\*.cs in memory (no .exe needed) and starts the WPF UI.
# Used when Smart App Control blocks locally built executables.

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Definition
$fw = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$env:CALMSIGHT_HOME = $root

$src = @(Get-ChildItem (Join-Path $root "src") -Filter *.cs | ForEach-Object { $_.FullName })

Add-Type -Path $src -ReferencedAssemblies @(
    "System.dll",
    "System.Core.dll",
    "$fw\System.Xaml.dll",
    "$fw\WPF\WindowsBase.dll",
    "$fw\WPF\PresentationCore.dll",
    "$fw\WPF\PresentationFramework.dll"
)

[CalmSight.Program]::Main()
