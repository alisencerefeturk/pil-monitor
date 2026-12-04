# PilMonitor.exe'yi Windows'un kendi .NET Framework derleyicisiyle derler (indirme gerekmez).
$ErrorActionPreference = 'Stop'
$fw = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$wm = "$env:WINDIR\System32\WinMetadata"
$out = Join-Path $PSScriptRoot 'PilMonitor.exe'
$running = Get-Process PilMonitor -ErrorAction SilentlyContinue
if ($running) { $running | Stop-Process -Force; Start-Sleep -Milliseconds 500 }
& "$fw\csc.exe" /nologo /codepage:65001 /target:winexe /optimize+ /out:$out `
    /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Management.dll /r:System.Xml.dll /r:System.Xml.Linq.dll `
    /r:"$fw\System.Runtime.dll" /r:"$fw\System.Runtime.InteropServices.WindowsRuntime.dll" `
    /r:"$wm\Windows.Devices.winmd" /r:"$wm\Windows.Foundation.winmd" /r:"$wm\Windows.Storage.winmd" `
    (Join-Path $PSScriptRoot 'PilMonitor.cs') (Join-Path $PSScriptRoot 'SvgIcon.cs') (Join-Path $PSScriptRoot 'MoreDevices.cs')
if ($LASTEXITCODE -ne 0) { throw "Derleme başarısız" }
"Derlendi: $out"
