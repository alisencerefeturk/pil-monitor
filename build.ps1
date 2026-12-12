# PilMonitor.exe'yi Windows'un kendi .NET Framework derleyicisiyle derler (indirme gerekmez).
#   -NoStop : çalışan PilMonitor'u kapatma (uygulamanın kendi güncelleyicisi kullanır)
#   -Out    : exe'yi başka bir yere yaz (varsayılan: bu klasördeki PilMonitor.exe)
param([switch]$NoStop, [string]$Out)
$ErrorActionPreference = 'Stop'
$fw = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$wm = "$env:WINDIR\System32\WinMetadata"
$out = if ($Out) { $Out } else { Join-Path $PSScriptRoot 'PilMonitor.exe' }
if (-not $NoStop) {
    $running = Get-Process PilMonitor -ErrorAction SilentlyContinue
    if ($running) { $running | Stop-Process -Force; Start-Sleep -Milliseconds 500 }
}
# Sürüm numarası surum.txt'den exe'ye gömülür (güncelleyici bununla karşılaştırır).
$surumFile = Join-Path $PSScriptRoot 'surum.txt'
$surum = if (Test-Path $surumFile) { (Get-Content $surumFile -TotalCount 1).Trim() } else { '0.0.0' }
$manifest = Join-Path $PSScriptRoot 'PilMonitor.manifest'
$surumCs = Join-Path $env:TEMP "PilMonitor-surum-$PID.cs"
[IO.File]::WriteAllText($surumCs, "namespace PilMonitor { static class BuildInfo { public const string Version = `"$surum`"; } }")
try {
    & "$fw\csc.exe" /nologo /codepage:65001 /target:winexe /optimize+ /out:$out "/win32manifest:$manifest" `
        /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Management.dll /r:System.Xml.dll /r:System.Xml.Linq.dll `
        /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll `
        /r:"$fw\System.Runtime.dll" /r:"$fw\System.Runtime.InteropServices.WindowsRuntime.dll" `
        /r:"$wm\Windows.Devices.winmd" /r:"$wm\Windows.Foundation.winmd" /r:"$wm\Windows.Storage.winmd" `
        (Join-Path $PSScriptRoot 'PilMonitor.cs') (Join-Path $PSScriptRoot 'SvgIcon.cs') (Join-Path $PSScriptRoot 'MoreDevices.cs') `
        (Join-Path $PSScriptRoot 'TaskbarBadge.cs') (Join-Path $PSScriptRoot 'Updater.cs') $surumCs
    if ($LASTEXITCODE -ne 0) { throw "Derleme başarısız" }
}
finally { Remove-Item $surumCs -ErrorAction SilentlyContinue }
"Derlendi: $out (sürüm $surum)"
