@echo off
setlocal
set "RESTOPANEL_DEMO_SCRIPT=%~f0"
"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe" -NoLogo -NoProfile -Command "$code = [IO.File]::ReadAllText($env:RESTOPANEL_DEMO_SCRIPT); $marker = [regex]::Match($code, '(?m)^:POWERSHELL\r?$'); if (-not $marker.Success) { throw 'Demo menu could not be read.' }; & ([ScriptBlock]::Create($code.Substring($marker.Index + $marker.Length)))"
if errorlevel 1 pause
exit /b
:POWERSHELL
$ErrorActionPreference = 'Stop'

function Get-DemoMutexName([string] $Database) {
    # Match Program.cs so demo files cannot be removed while the app has them open.
    $sha256 = [Security.Cryptography.SHA256]::Create()
    try {
        $bytes = [Text.Encoding]::UTF8.GetBytes($Database.ToUpperInvariant())
        $hash = [BitConverter]::ToString($sha256.ComputeHash($bytes)).Replace('-', '')
        return 'Local\RestoPanel-' + $hash.Substring(0, 20)
    }
    finally { $sha256.Dispose() }
}

function Remove-DemoData([string] $Workspace) {
    $workspacePath = [IO.Path]::GetFullPath($Workspace)
    $demoDirectory = Join-Path $workspacePath 'demo'
    if (-not [IO.Directory]::Exists($demoDirectory)) { return $false }
    foreach ($directory in @($workspacePath, $demoDirectory)) {
        if ((Get-Item -LiteralPath $directory -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) {
            throw 'Demo klasörü bir bağlantı olduğu için silme iptal edildi.'
        }
    }

    $database = Join-Path $demoDirectory 'restopanel-demo.db'
    $mutex = [Threading.Mutex]::new($false, (Get-DemoMutexName $database))
    try {
        try { $locked = $mutex.WaitOne(0) }
        catch [Threading.AbandonedMutexException] { $locked = $true }
        if (-not $locked) { throw 'Demo çalışma alanı açık. Önce RestoPanel demo penceresini kapat.' }

        try {
            $files = @()
            foreach ($suffix in @('', '-wal', '-shm', '-journal')) {
                $path = $database + $suffix
                if (-not (Test-Path -LiteralPath $path)) { continue }
                $item = Get-Item -LiteralPath $path -Force
                if ($item.PSIsContainer -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
                    throw 'Beklenmeyen demo dosyası bulundu. Silme iptal edildi.'
                }
                $files += $item
            }
            if ($files.Count -eq 0) { return $false }

            # Move all database files together before deleting them. Restore any already
            # moved files if a file cannot be moved, so the active database stays intact.
            $holding = Join-Path $demoDirectory ('demo-sil-' + [Guid]::NewGuid().ToString('N'))
            $null = [IO.Directory]::CreateDirectory($holding)
            $moved = @()
            try {
                foreach ($file in $files) {
                    [IO.File]::Move($file.FullName, (Join-Path $holding $file.Name))
                    $moved += $file
                }
            }
            catch {
                foreach ($file in $moved) {
                    [IO.File]::Move((Join-Path $holding $file.Name), $file.FullName)
                }
                [IO.Directory]::Delete($holding)
                throw
            }
            try {
                foreach ($file in $moved) { [IO.File]::Delete((Join-Path $holding $file.Name)) }
                [IO.Directory]::Delete($holding)
            }
            catch {
                throw "Demo verileri aktif çalışma alanından kaldırıldı. Silinemeyen dosyalar şu klasörde: $holding"
            }
            return $true
        }
        finally { $mutex.ReleaseMutex() }
    }
    finally { $mutex.Dispose() }
}

function Find-RestoPanel([string] $LauncherDirectory) {
    $buildPath = 'bin\Release\net10.0-windows\RestoPanel.exe'
    $locations = @(
        (Join-Path $LauncherDirectory 'RestoPanel.exe')
        (Join-Path $LauncherDirectory 'Administration_System.exe')
        (Join-Path (Split-Path $LauncherDirectory -Parent) $buildPath)
        (Join-Path ([Environment]::GetFolderPath('UserProfile')) ('source\C#Lessons\Administration_System\' + $buildPath))
    )
    foreach ($path in $locations) {
        if (Test-Path -LiteralPath $path -PathType Leaf) { return $path }
    }
    throw 'RestoPanel.exe bulunamadı. Demo.bat dosyasını EXE ile aynı klasöre koy.'
}

function Show-DemoMenu([string] $LauncherDirectory, [string] $Workspace) {
    while ($true) {
        Write-Host ''
        Write-Host 'RestoPanel Demo' -ForegroundColor Cyan
        Write-Host '1  Demo verilerini yükle ve RestoPanel''i aç'
        Write-Host '2  Demo verilerini sil'
        Write-Host '0  Çıkış'
        $choice = (Read-Host 'Seçim').Trim()
        try {
            switch ($choice) {
                '1' {
                    $app = Find-RestoPanel $LauncherDirectory
                    Write-Host 'Demo hesapları: manager / waiter / cashier / developer'
                    Write-Host 'Demo şifresi: RestoDemo2026!'
                    $demoPath = Join-Path $Workspace 'demo'
                    $appArguments = @('--demo', '--data-dir', ('"' + $demoPath + '"'))
                    Start-Process -FilePath $app -ArgumentList $appArguments -WorkingDirectory (Split-Path $app -Parent) -WindowStyle Normal
                }
                '2' {
                    Write-Host 'Demo siparişleri ve demo hesaplarında yaptığın değişiklikler de silinecek.' -ForegroundColor Yellow
                    if ((Read-Host 'Onaylamak için SIL yaz').Trim() -ine 'SIL') {
                        Write-Host 'Silme iptal edildi.'
                        continue
                    }
                    if (Remove-DemoData $Workspace) {
                        Write-Host 'Demo verileri silindi. Yeni örnek veri yüklemek için 1''i seç.' -ForegroundColor Green
                    }
                    else { Write-Host 'Silinecek demo verisi bulunamadı.' }
                }
                '0' { return }
                default { Write-Host '1, 2 veya 0 gir.' -ForegroundColor Yellow }
            }
        }
        catch { Write-Host $_.Exception.Message -ForegroundColor Red }
    }
}

Show-DemoMenu (Split-Path -LiteralPath $env:RESTOPANEL_DEMO_SCRIPT) (Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'RestoPanel')
