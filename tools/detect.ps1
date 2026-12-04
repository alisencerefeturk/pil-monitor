# Bilgisayara bağlı cihazlardan hangilerinin PilMonitor tarafından desteklendiğini listeler.
# Yalnız okur: cihaza komut göndermez, hiçbir ayarı değiştirmez.
#
#   powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\detect.ps1          # donanım listesi (hızlı)
#   powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\detect.ps1 -Dump    # + PilMonitor.exe --dump ile gerçek pil okuması (~40 sn)
#   powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\detect.ps1 -Json    # ajanlar için makine okunur çıktı
param([switch]$Dump, [switch]$Json)
$ErrorActionPreference = 'Continue'
$root = Split-Path $PSScriptRoot -Parent

# Desteklenen donanım. Durum: destekli | kismi | desteklenmiyor
function Get-Support([string]$vid, [string]$prod) {
    switch ($vid) {
        '046D' { return @{ Ad = 'Logitech (alıcı ya da cihaz)'; Durum = 'kismi'; Not = 'Kablosuz cihaz HID++ 2.0 UNIFIED_BATTERY (0x1004) bildiriyorsa okunur (doğrulanan: G309). Eski BATTERY_STATUS (0x1000) cihazları henüz yok; kablolu cihaz ve diğer Logitech ürünleri yok sayılır.' } }
        '1038' {
            if ($prod -eq '227E') { return @{ Ad = 'SteelSeries Arctis Nova 7 Gen 2 (alıcı)'; Durum = 'destekli'; Not = '' } }
            if ($prod -eq '227C') { return @{ Ad = 'SteelSeries Arctis Nova 7 Gen 2 (kablo)'; Durum = 'destekli'; Not = 'Kablo takılı = şarj oluyor sayılır.' } }
            return @{ Ad = "SteelSeries PID $prod"; Durum = 'desteklenmiyor'; Not = 'Başka SteelSeries kulaklıklar farklı protokol kullanır (docs/PROTOKOLLER.md).' }
        }
        '054C' {
            if ($prod -eq '0CE6') { return @{ Ad = 'Sony DualSense'; Durum = 'destekli'; Not = 'USB ya da Bluetooth.' } }
            if ($prod -eq '0DF2') { return @{ Ad = 'Sony DualSense Edge'; Durum = 'destekli'; Not = 'USB ya da Bluetooth.' } }
            if ($prod -in '05C4', '09CC') { return @{ Ad = 'Sony DualShock 4'; Durum = 'desteklenmiyor'; Not = '' } }
            return $null
        }
        '3151' {
            if ($prod -eq '5026') { return @{ Ad = 'Attack Shark 2.4 GHz alıcı (X82 Pro HE vb.)'; Durum = 'destekli'; Not = 'Şarj durumu protokolde yok.' } }
            return @{ Ad = "Attack Shark PID $prod"; Durum = 'desteklenmiyor'; Not = 'Kablolu klavye arayüzü olabilir (alıcıyla birlikteyse şarj belirtisi sayılır).' }
        }
        '004C' {
            # PilMonitor.cs AirPodsWatcher.Models ile aynı liste (orada bayt sırası ters yazılı: 0x1420 = 2014).
            $m = @{ '2002' = 'AirPods'; '200F' = 'AirPods 2'; '2013' = 'AirPods 3'; '2019' = 'AirPods 4'; '201B' = 'AirPods 4 ANC'; '200E' = 'AirPods Pro'; '2014' = 'AirPods Pro 2'; '2024' = 'AirPods Pro 2 (USB-C)'; '2027' = 'AirPods Pro 3'; '200A' = 'AirPods Max'; '201F' = 'AirPods Max (USB-C)' }
            $n = if ($m.ContainsKey($prod)) { $m[$prod] } else { "Apple PID $prod" }
            if ($n -like 'AirPods*') { return @{ Ad = $n; Durum = 'destekli'; Not = 'BLE reklamından okunur: kulaklık kutudan çıkınca ya da kutu kapağı açılınca görünür.' } }
            return $null
        }
    }
    return $null
}

$rx = 'VID(?:_|&(?:0001|0002|01|02))([0-9A-F]{4})[&_]PID[_&]([0-9A-F]{4})'
$found = @{}
foreach ($d in Get-PnpDevice -PresentOnly -ErrorAction SilentlyContinue) {
    $id = [string]$d.InstanceId
    if ($id -notmatch $rx) { continue }
    $vid = $Matches[1].ToUpper(); $pidv = $Matches[2].ToUpper()
    $s = Get-Support $vid $pidv
    if (-not $s) { continue }
    $tr = if ($id -match '^(BTHENUM|BTHLE|BTHLEDEVICE)') { 'Bluetooth' } elseif ($id -match '\{00001124|\{00001812') { 'Bluetooth' } else { 'USB' }
    $k = "$vid`:$pidv`:$tr"
    if (-not $found.ContainsKey($k)) {
        $found[$k] = [pscustomobject]@{ Cihaz = $s.Ad; VidPid = "$vid`:$pidv"; Baglanti = $tr; Destek = $s.Durum; Not = $s.Not }
    }
}

# Pilini Windows'a bildiren Bluetooth cihazları (genel yol; şarj durumu yok).
$bk = '{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2'; $ck = '{83DA6326-97A6-4088-9453-A1923F573B29} 15'
foreach ($d in Get-PnpDevice -PresentOnly -Class Bluetooth -ErrorAction SilentlyContinue) {
    if ($d.InstanceId -notmatch '^(BTHLE|BTHENUM)\\DEV_') { continue }
    $b = (Get-PnpDeviceProperty -InstanceId $d.InstanceId -KeyName $bk -ErrorAction SilentlyContinue).Data
    $c = (Get-PnpDeviceProperty -InstanceId $d.InstanceId -KeyName $ck -ErrorAction SilentlyContinue).Data
    if ($b -is [byte] -or $b -is [int] -or $b -is [uint32]) {
        $found["win:$($d.InstanceId)"] = [pscustomobject]@{ Cihaz = $d.FriendlyName; VidPid = '-'; Baglanti = 'Bluetooth'; Destek = 'destekli'; Not = "Windows pil özelliği: %$b$(if ($c -ne $true) { ' (şu an bağlı değil)' })" }
    }
}

$list = @($found.Values | Sort-Object Destek, Cihaz)
$dumpLines = @()
if ($Dump) {
    $exe = Join-Path $root 'PilMonitor.exe'
    if (-not (Test-Path $exe)) { $dumpLines = @('PilMonitor.exe yok: önce install.ps1 çalıştırın.') }
    else {
        $out = Join-Path $env:TEMP ('pilmonitor-dump-' + [guid]::NewGuid().ToString('N') + '.txt')
        if (-not $Json) { Write-Host 'Pil okuması yapılıyor (~40 sn; AirPods için kutu kapağını açık tutun)...' }
        Start-Process $exe -ArgumentList '--dump', "`"$out`"" -Wait -WindowStyle Hidden
        if (Test-Path $out) { $dumpLines = @(Get-Content $out -Encoding UTF8); Remove-Item $out -ErrorAction SilentlyContinue }
        else { $dumpLines = @('Okuma çıktısı oluşmadı.') }
    }
}

if ($Json) {
    [pscustomobject]@{ cihazlar = $list; okuma = $dumpLines } | ConvertTo-Json -Depth 4
}
else {
    if ($list.Count -eq 0) { Write-Host 'Desteklenen ya da tanınan bir cihaz bulunamadı.' }
    else { $list | Format-Table -AutoSize -Wrap | Out-String -Width 200 | Write-Host }
    if ($Dump) {
        Write-Host '--- PilMonitor okuması (satırlar: ad, yüzde, şarj, bağlı, ayrıntı) ---'
        $dumpLines | ForEach-Object { Write-Host $_ }
    }
}
