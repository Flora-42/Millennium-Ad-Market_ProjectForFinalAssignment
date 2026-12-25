$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot\..
& .\build.cmd
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
New-Item -ItemType Directory -Force test-output | Out-Null
$p = Start-Process .\AdMarket.exe -ArgumentList '--test ".\test-output"' -PassThru -Wait
if ($p.ExitCode -ne 0) { throw 'Tests failed; inspect test-output' }
New-Item -ItemType Directory -Force submissions | Out-Null
Compress-Archive -Path src,samples,docs,tests,tools,prototypes,build.cmd,README.md,scripts -DestinationPath submissions\AdMarket_Source.zip -Force
Compress-Archive -Path AdMarket.exe,adstore.dll,samples -DestinationPath submissions\AdMarket_Win64.zip -Force
Copy-Item 'samples\千禧广告集市.adb' submissions\Sample_Ads.adb -Force
Copy-Item docs\run.md submissions\Run_Instructions.md -Force
Write-Host 'Packages built; verify final report and commit/tag separately.'
