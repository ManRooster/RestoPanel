$ErrorActionPreference = 'Stop'
$taskRoot = Split-Path $PSScriptRoot -Parent
Push-Location $taskRoot
try {
    dotnet restore Administration_System.slnx
    if ($LASTEXITCODE -ne 0) { throw 'Restore failed.' }
    dotnet build Administration_System.slnx --configuration Release --no-restore --nologo
    if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
    dotnet test --project tests/RestoPanel.Tests/RestoPanel.Tests.csproj --configuration Release --no-build --no-restore
    if ($LASTEXITCODE -ne 0) { throw 'Tests failed.' }
    $taskSmokeExe = Join-Path $taskRoot 'tools/RestoPanel.Smoke/bin/Release/net10.0-windows/RestoPanel.Smoke.exe'
    $taskSmokeOutput = Join-Path $taskRoot ('artifacts/ui-' + [Guid]::NewGuid().ToString('N'))
    $taskProcess = Start-Process -FilePath $taskSmokeExe -ArgumentList ('"' + $taskSmokeOutput + '"') -WindowStyle Hidden -PassThru -Wait
    if ($taskProcess.ExitCode -ne 0) { throw "UI smoke failed. Inspect $taskSmokeOutput" }
    Get-Content -LiteralPath (Join-Path $taskSmokeOutput 'smoke-result.txt')
} finally { Pop-Location }
