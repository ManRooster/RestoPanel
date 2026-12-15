param([string]$OutputDirectory = '')
$ErrorActionPreference = 'Stop'
$taskRoot = Split-Path $PSScriptRoot -Parent
if ([string]::IsNullOrWhiteSpace($OutputDirectory)) { $OutputDirectory = Join-Path $taskRoot 'artifacts' }
$taskOutput = [System.IO.Path]::GetFullPath($OutputDirectory)
$taskPackage = Join-Path $taskOutput ('publish-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $taskPackage -Force | Out-Null
dotnet publish (Join-Path $taskRoot 'Administration_System.csproj') --configuration Release --runtime win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None -p:DebugSymbols=false --output $taskPackage
if ($LASTEXITCODE -ne 0) { throw 'Publish failed.' }
Copy-Item -LiteralPath (Join-Path $taskRoot 'docs/QUICK_START.txt'), (Join-Path $taskRoot 'LICENSE') -Destination $taskPackage
$taskDemoLauncher = '@echo off' + [Environment]::NewLine + 'start "" "%~dp0Administration_System.exe" --demo' + [Environment]::NewLine
[System.IO.File]::WriteAllText((Join-Path $taskPackage 'Demo.bat'), $taskDemoLauncher, [System.Text.Encoding]::ASCII)
$taskZip = Join-Path $taskOutput 'RestoPanel-win-x64.zip'
Compress-Archive -LiteralPath (Get-ChildItem -LiteralPath $taskPackage -File | Select-Object -ExpandProperty FullName) -DestinationPath $taskZip -Force
$taskHash = Get-FileHash -LiteralPath $taskZip -Algorithm SHA256
[System.IO.File]::WriteAllText((Join-Path $taskOutput 'RestoPanel-win-x64.sha256'), ($taskHash.Hash.ToLowerInvariant() + '  RestoPanel-win-x64.zip' + [Environment]::NewLine))
Write-Output "Windows package: $taskZip"
Write-Output "SHA256: $($taskHash.Hash)"
