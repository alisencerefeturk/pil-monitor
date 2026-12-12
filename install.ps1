# PilMonitor kurulum / kaldırma betiği. Yönetici izni gerekmez, internetten hiçbir şey indirmez.
#
#   powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1               # derle ve başlat
#   powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1 -Autostart    # + Windows ile başlat (HKCU Run)
#   powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1 -NoStart      # yalnız derle
#   powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1 -Uninstall    # durdur + otomatik başlatmayı kaldır
#   powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1 -Uninstall -Purge   # + %APPDATA%\PilMonitor'u sil
#
# Çıkış kodu: 0 başarılı, 1 hata (mesaj "[PilMonitor] HATA:" ile başlar).
param(
    [switch]$Autostart,
    [switch]$NoStart,
    [switch]$Uninstall,
    [switch]$Purge
)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$exe = Join-Path $root 'PilMonitor.exe'
$runKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
function Write-Step([string]$m) { Write-Host "[PilMonitor] $m" }

try {
    if ($Uninstall) {
        Get-Process PilMonitor -ErrorAction SilentlyContinue | Stop-Process -Force
        if (Get-ItemProperty $runKey -Name PilMonitor -ErrorAction SilentlyContinue) {
            Remove-ItemProperty $runKey -Name PilMonitor
            Write-Step 'Otomatik başlatma kaldırıldı.'
        }
        if ($Purge) {
            Remove-Item (Join-Path $env:APPDATA 'PilMonitor') -Recurse -Force -ErrorAction SilentlyContinue
            Remove-Item (Join-Path $env:LOCALAPPDATA 'PilMonitor') -Recurse -Force -ErrorAction SilentlyContinue
            Write-Step 'Kayıtlı son durumlar, ayarlar ve güncelleme dosyaları silindi (%APPDATA%\PilMonitor, %LOCALAPPDATA%\PilMonitor).'
        }
        Write-Step 'Kaldırma tamam. Klasörü silmek yeterli; başka iz yok.'
        exit 0
    }

    # 1) Ön koşullar: Windows 10/11 64 bit, Windows'la gelen .NET Framework 4 derleyicisi ve WinRT meta verileri.
    $os = [Environment]::OSVersion.Version
    if ($os.Major -lt 10) { throw "Windows 10 ya da 11 gerekir (bulunan: $os)." }
    if (-not [Environment]::Is64BitOperatingSystem) { throw '64 bit Windows gerekir.' }
    $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    if (-not (Test-Path $csc)) { throw ".NET Framework 4 derleyicisi bulunamadı: $csc (Windows özelliklerinden '.NET Framework 4.8' açık olmalı)." }
    foreach ($w in 'Windows.Devices.winmd', 'Windows.Foundation.winmd', 'Windows.Storage.winmd') {
        if (-not (Test-Path (Join-Path $env:WINDIR "System32\WinMetadata\$w"))) { throw "WinRT meta verisi eksik: $w" }
    }
    Write-Step "Ön koşullar tamam (Windows $($os.Major).$($os.Build), .NET Framework 4 derleyicisi)."

    # 2) Derle (çalışan kopyayı build.ps1 kendisi kapatır).
    & (Join-Path $root 'build.ps1') | ForEach-Object { Write-Step $_ }
    if (-not (Test-Path $exe)) { throw 'Derleme çıktısı oluşmadı.' }

    # 3) Otomatik başlatma: yalnız -Autostart ile yazılır (başka klasörü gösteren eski değer de ancak o zaman değişir).
    $want = '"' + $exe + '"'
    $cur = (Get-ItemProperty $runKey -Name PilMonitor -ErrorAction SilentlyContinue).PilMonitor
    if ($Autostart) {
        Set-ItemProperty $runKey -Name PilMonitor -Value $want
        if ($cur -and $cur -ne $want) { Write-Step "Otomatik başlatma yolu güncellendi: $cur -> $want" }
        else { Write-Step 'Otomatik başlatma açık (HKCU\...\Run\PilMonitor). Tepsi menüsünden kapatılabilir.' }
    }
    elseif ($cur -eq $want) { Write-Step 'Otomatik başlatma zaten açık.' }
    elseif ($cur) { Write-Step "UYARI: Otomatik başlatma başka bir klasörü gösteriyor: $cur (bu klasöre çevirmek için -Autostart)." }
    else { Write-Step 'Otomatik başlatma kapalı (açmak için: -Autostart ya da tepsi menüsü).' }

    # 4) Başlat.
    if (-not $NoStart) {
        Start-Process $exe
        Start-Sleep -Seconds 2
        if (Get-Process PilMonitor -ErrorAction SilentlyContinue) {
            Write-Step 'Çalışıyor. Simge görev çubuğunun sağında; gizli simgelerde (^) olabilir, sürükleyip sabitleyin.'
        }
        else { throw 'Uygulama başlatıldı ama çalışmıyor.' }
    }
    Write-Step 'Cihaz tespiti için: powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\detect.ps1 -Dump'
    exit 0
}
catch {
    Write-Host "[PilMonitor] HATA: $($_.Exception.Message)"
    exit 1
}
