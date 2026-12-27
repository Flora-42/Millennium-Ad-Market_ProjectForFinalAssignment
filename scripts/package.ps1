$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot\..
& .\verify.cmd
if ($LASTEXITCODE -ne 0) { throw 'Build or tests failed' }
New-Item -ItemType Directory -Force submissions | Out-Null
$items = @('src','samples','docs','tests','tools','verify.cmd','build.cmd','README.md','scripts')
if (Test-Path -LiteralPath 'prototypes') { $items += 'prototypes' }
Compress-Archive -Path $items -DestinationPath submissions\AdMarket_Source.zip -Force
Compress-Archive -Path AdMarket.exe,adstore.dll,samples -DestinationPath submissions\AdMarket_Win64.zip -Force
Copy-Item 'samples\千禧广告集市.adb' submissions\Sample_Ads.adb -Force
Copy-Item docs\run.md submissions\Run_Instructions.md -Force
Write-Host 'Packages built; verify final report and commit/tag separately.'
