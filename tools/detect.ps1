# Bilgisayara bağlı cihazlardan hangilerinin PilMonitor tarafından desteklendiğini listeler.
# Yalnız okur: cihaza komut göndermez, hiçbir ayarı değiştirmez.
#
#   powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\detect.ps1          # tanınan cihazlar (hızlı)
#   powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\detect.ps1 -Dump    # + PilMonitor.exe ile gerçek pil okuması (~40 sn)
#   powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\detect.ps1 -All     # + tanınmayan USB/Bluetooth cihazları ("başka cihaz var mı?" için)
#   powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\detect.ps1 -Json    # ajanlar için makine okunur çıktı
#
# Destek durumu:
#   dogrulandi     : gerçek cihazda denendi, çalışıyor
#   test-edilmedi  : herkese açık protokol belgesine göre eklendi, gerçek cihazda henüz denenmedi
#   kismi          : bazı modeller okunur (Not sütununa bak)
#   desteklenmiyor : tanındı ama pili okunamıyor
param([switch]$Dump, [switch]$All, [switch]$Json)
$ErrorActionPreference = 'Continue'
$root = Split-Path $PSScriptRoot -Parent

# --- Destek tablosu: MoreDevices.cs ve PilMonitor.cs ile aynı tutulmalı.
$T = @{}
function Add-Dev([string]$vid, [string[]]$pids, [string]$name, [string]$state, [string]$note) {
    foreach ($p in $pids) { $T["$vid`:$p"] = @{ Ad = $name; Durum = $state; Not = $note } }
}
# Sony
Add-Dev '054C' @('0CE6') 'Sony DualSense' 'dogrulandi' 'USB ya da Bluetooth.'
Add-Dev '054C' @('0DF2') 'Sony DualSense Edge' 'test-edilmedi' 'USB ya da Bluetooth.'
Add-Dev '054C' @('05C4', '09CC') 'Sony DualShock 4' 'test-edilmedi' 'USB ya da Bluetooth.'
Add-Dev '054C' @('0BA0') 'Sony DualShock 4 kablosuz adaptör' 'test-edilmedi' ''
# Nintendo
Add-Dev '057E' @('2009') 'Nintendo Switch Pro Controller' 'kismi' 'Pil yalnız Steam/BetterJoy kolu tam rapor moduna aldıysa görünür (komut göndermiyoruz).'
Add-Dev '057E' @('2006', '2007', '200E') 'Nintendo Joy-Con' 'kismi' 'Pil yalnız Steam/BetterJoy kolu tam rapor moduna aldıysa görünür.'
# Microsoft Xbox
Add-Dev '045E' @('02E6', '02FE') 'Xbox Kablosuz Adaptör' 'test-edilmedi' 'XInput ile yaklaşık seviye (4 kademe).'
Add-Dev '045E' @('02FD', '0B20', '0B13', '0B05', '0B22', '0B12', '0B00', '02EA', '02DD', '02D1') 'Xbox kumandası' 'test-edilmedi' 'Bluetooth: Windows pil özelliği varsa tam yüzde, yoksa XInput yaklaşık seviye; USB kabloyla pil gösterilmez.'
# Logitech
Add-Dev '046D' @('C52B', 'C532', 'C534', 'C539', 'C53A', 'C53D', 'C53F', 'C541', 'C543', 'C545', 'C547', 'C548', 'C54D') 'Logitech alıcı (Unifying / Bolt / LIGHTSPEED)' 'kismi' 'HID++ 2.0 cihazlar okunur (pil özelliği 0x1004/0x1000/0x1001/0x1F20; doğrulanan: G309). Çok eski HID++ 1.0 cihazlar okunmaz.'
Add-Dev '046D' @('0A66') 'Logitech G533' 'test-edilmedi' ''
Add-Dev '046D' @('0AC4') 'Logitech G535' 'test-edilmedi' ''
Add-Dev '046D' @('0A5C', '0A89') 'Logitech G633/G635' 'test-edilmedi' ''
Add-Dev '046D' @('0A5B', '0A87') 'Logitech G933/G935' 'test-edilmedi' ''
Add-Dev '046D' @('0AB5', '0AFE', '0B1F') 'Logitech G733' 'test-edilmedi' ''
Add-Dev '046D' @('0AA7', '0AAA', '0ABA', '0AFB', '0AFC') 'Logitech G Pro X Wireless' 'test-edilmedi' ''
Add-Dev '046D' @('0AF7') 'Logitech G Pro X 2 LIGHTSPEED' 'desteklenmiyor' 'Farklı protokol (henüz yok).'
# SteelSeries
Add-Dev '1038' @('227E') 'SteelSeries Arctis Nova 7 Gen 2' 'dogrulandi' ''
Add-Dev '1038' @('227C') 'SteelSeries Arctis Nova 7 Gen 2 (kablo)' 'dogrulandi' 'Kablo takılı = şarj oluyor sayılır.'
Add-Dev '1038' @('22A1', '22A9', '22A5', '22A7', '2298', '2258', '229E', '22AD', '22AB', '2202', '2206', '220A', '223A', '227A', '22A4') 'SteelSeries Arctis Nova 7 / 7X / 7P' 'test-edilmedi' ''
Add-Dev '1038' @('12F2', '12F6') 'SteelSeries Arctis Nova 4' 'test-edilmedi' 'Yaklaşık (5 seviye).'
Add-Dev '1038' @('2269', '226D') 'SteelSeries Arctis Nova 3 Wireless' 'test-edilmedi' ''
Add-Dev '1038' @('220E', '2212', '2216', '2236') 'SteelSeries Arctis 7+' 'test-edilmedi' ''
Add-Dev '1038' @('2232', '2253', '2264') 'SteelSeries Arctis Nova 5' 'test-edilmedi' ''
Add-Dev '1038' @('12E0', '12E5', '225D') 'SteelSeries Arctis Nova Pro Wireless' 'test-edilmedi' ''
Add-Dev '1038' @('12B3', '12B6', '12D7', '12D5', '12D0', '12D2') 'SteelSeries Arctis 1 / 7X / 7P Wireless' 'test-edilmedi' 'Şarj durumu bildirmez.'
Add-Dev '1038' @('1260', '12AD') 'SteelSeries Arctis 7' 'test-edilmedi' 'Şarj durumu bildirmez.'
Add-Dev '1038' @('12C2', '12C4') 'SteelSeries Arctis 9' 'test-edilmedi' ''
Add-Dev '1038' @('1290') 'SteelSeries Arctis Pro Wireless' 'test-edilmedi' 'Yaklaşık (5 seviye), şarj bildirmez (değiştirilebilir pil).'
Add-Dev '1038' @('1838', '183A', '1878', '187A') 'SteelSeries Aerox 3 Wireless' 'test-edilmedi' ''
Add-Dev '1038' @('1852', '1854', '185C', '185E', '1860', '1862') 'SteelSeries Aerox 5 Wireless' 'test-edilmedi' ''
Add-Dev '1038' @('1858', '185A', '1874', '1876') 'SteelSeries Aerox 9 Wireless' 'test-edilmedi' ''
Add-Dev '1038' @('1840', '1842', '1848', '184A') 'SteelSeries Prime (Mini) Wireless' 'test-edilmedi' ''
Add-Dev '1038' @('1830', '1872') 'SteelSeries Rival 3 Wireless' 'test-edilmedi' ''
# HyperX (HP ve Kingston)
Add-Dev '03F0' @('0696', '018B') 'HyperX Cloud II Wireless' 'test-edilmedi' ''
Add-Dev '03F0' @('098D') 'HyperX Cloud Alpha Wireless' 'test-edilmedi' ''
Add-Dev '0951' @('1718') 'HyperX Cloud II Wireless (Kingston)' 'desteklenmiyor' 'Eski Kingston sürümü (henüz yok).'
Add-Dev '0951' @('16C4', '1723') 'HyperX Cloud Flight' 'desteklenmiyor' 'Henüz yok.'
# Corsair
Add-Dev '1B1C' @('0A0C', '0A2B', '1B23', '1B25', '1B27', '0A14', '0A16', '0A1A', '0A51', '0A55', '0A75', '0A38', '0A4F') 'Corsair Void / HS70 Wireless' 'test-edilmedi' 'Şarjdayken yüzde gösterilmez (cihaz yanlış bildirir).'
Add-Dev '1B1C' @('0A64', '0A3E') 'Corsair Virtuoso XT / SE' 'test-edilmedi' ''
# Razer
Add-Dev '1532' @('007A', '007B', '0083', '007C', '007D', '0072', '0073', '00B6', '00B7', '00C2', '00C3', '00C4', '00C5', '00AA', '00AB', '00B9', '00A5', '00A6', '00C0', '00C1', '008F', '0090', '00A7', '00A8', '00AF', '00B0', '0086', '0088', '0080', '0077', '0094', '00B3') 'Razer kablosuz fare' 'test-edilmedi' ''
Add-Dev '1532' @('0258', '0271', '0292', '0290', '0298', '0296', '02B9', '02BA', '02D7', '02D5', '02D4', '02D2', '025A', '025C', '02CD') 'Razer kablosuz klavye' 'test-edilmedi' ''
# Attack Shark
Add-Dev '3151' @('5026') 'Attack Shark 2.4 GHz alıcı (X82 Pro HE vb.)' 'dogrulandi' 'Şarj, kablo takılınca yüzdedeki sıçramadan anlaşılır.'
Add-Dev '3151' @('5030') 'Attack Shark X82 Pro HE (USB modu)' 'dogrulandi' 'Pil alıcıdan okunur; USB modunda son okunan değer gösterilir.'

$AppleModels = @{ '2002' = 'AirPods'; '200F' = 'AirPods 2'; '2013' = 'AirPods 3'; '2019' = 'AirPods 4'; '201B' = 'AirPods 4 ANC'; '200E' = 'AirPods Pro'; '2014' = 'AirPods Pro 2'; '2024' = 'AirPods Pro 2 (USB-C)'; '2027' = 'AirPods Pro 3'; '200A' = 'AirPods Max'; '201F' = 'AirPods Max (USB-C)' }
$VendorNames = @{ '046D' = 'Logitech'; '1038' = 'SteelSeries'; '054C' = 'Sony'; '057E' = 'Nintendo'; '045E' = 'Microsoft'; '1532' = 'Razer'; '1B1C' = 'Corsair'; '03F0' = 'HP/HyperX'; '0951' = 'Kingston/HyperX'; '3151' = 'Attack Shark'; '004C' = 'Apple'; '2DC8' = '8BitDo'; '0B05' = 'ASUS'; '1E7D' = 'ROCCAT/Turtle Beach'; '10F5' = 'Turtle Beach'; '258A' = 'Glorious/SinoWealth'; '373B' = 'Pulsar'; '3554' = 'VXE/ATK'; '1915' = 'Nordic (çeşitli markalar)'; '0B0E' = 'Jabra' }

$rx = 'VID(?:_|&(?:0001|0002|01|02))([0-9A-F]{4})[&_]PID[_&]([0-9A-F]{4})'
$found = @{}; $unknown = @{}
$knownMacs = New-Object 'System.Collections.Generic.HashSet[string]'  # Bluetooth addresses of recognised devices
foreach ($d in Get-PnpDevice -PresentOnly -ErrorAction SilentlyContinue) {
    $id = [string]$d.InstanceId
    if ($id -notmatch $rx) { continue }
    $vid = $Matches[1].ToUpper(); $prod = $Matches[2].ToUpper()
    $bt = $id -match '^(BTHENUM|BTHLE|BTHLEDEVICE)' -or $id -match '\{00001124|\{00001812'
    $tr = if ($bt) { 'Bluetooth' } else { 'USB' }
    $s = $T["$vid`:$prod"]
    if (-not $s -and $vid -eq '004C' -and $AppleModels.ContainsKey($prod)) {
        $s = @{ Ad = $AppleModels[$prod]; Durum = $(if ($prod -eq '2014') { 'dogrulandi' } else { 'test-edilmedi' }); Not = 'Kulaklık kutudan çıkınca ya da kutu kapağı açılınca görünür.' }
    }
    $k = "$vid`:$prod`:$tr"
    if ($s) {
        if (-not $found.ContainsKey($k)) { $found[$k] = [pscustomobject]@{ Cihaz = $s.Ad; VidPid = "$vid`:$prod"; Baglanti = $tr; Destek = $s.Durum; Not = $s.Not } }
        if ($id -match '([0-9A-F]{12})(_|$)') { [void]$knownMacs.Add($Matches[1].ToUpper()) }
    }
    elseif ($All -and ($id -match '^(USB|HID|BTHENUM|BTHLE)') -and -not $unknown.ContainsKey($k) -and $vid -notin '8087', '8086', '1D6B', '0BDA', '13D3', '0489', '048D', '26CE', '05E3', '2109', '1A40', '0424', '174C', '152D' -and -not ($vid -eq '1462' -and $prod -like '7*') -and -not ($vid -eq '0B05' -and [string]$d.FriendlyName -match 'AURA|LED')) {
        $vn = if ($VendorNames.ContainsKey($vid)) { $VendorNames[$vid] } else { '?' }
        $unknown[$k] = [pscustomobject]@{ Cihaz = [string]$d.FriendlyName; Uretici = $vn; VidPid = "$vid`:$prod"; Baglanti = $tr; Sinif = [string]$d.Class; Id = $id }
    }
}

# Pilini Windows'a bildiren Bluetooth cihazları (genel yol: Ayarlar > Bluetooth'ta yüzde görünen her cihaz).
$bk = '{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2'; $ck = '{83DA6326-97A6-4088-9453-A1923F573B29} 15'
# Speakers/headsets that report over the hands-free profile: Windows keeps the value on the "Hands-Free AG" node.
$hfBat = @{}
foreach ($h in Get-PnpDevice -PresentOnly -ErrorAction SilentlyContinue | Where-Object { $_.InstanceId -like 'BTHENUM\{0000111E-*' -and $_.InstanceId -notlike '*VID&0001004C*' }) {
    if ($h.InstanceId -notmatch '&([0-9A-F]{12})_C[0-9A-F]+$') { continue }
    $hb = (Get-PnpDeviceProperty -InstanceId $h.InstanceId -KeyName $bk -ErrorAction SilentlyContinue).Data
    if ($hb -is [byte] -or $hb -is [int] -or $hb -is [uint32]) { $hfBat[$Matches[1].ToUpper()] = $hb }
}
foreach ($d in Get-PnpDevice -PresentOnly -Class Bluetooth -ErrorAction SilentlyContinue) {
    if ($d.InstanceId -notmatch '^(BTHLE|BTHENUM)\\DEV_([0-9A-F]{12})') { continue }
    $mac = $Matches[2].ToUpper()
    $b = (Get-PnpDeviceProperty -InstanceId $d.InstanceId -KeyName $bk -ErrorAction SilentlyContinue).Data
    if ($null -eq $b -and $hfBat.ContainsKey($mac)) { $b = $hfBat[$mac] }
    $c = (Get-PnpDeviceProperty -InstanceId $d.InstanceId -KeyName $ck -ErrorAction SilentlyContinue).Data
    if ($b -is [byte] -or $b -is [int] -or $b -is [uint32]) {
        $found["win:$($d.InstanceId)"] = [pscustomobject]@{ Cihaz = $d.FriendlyName; VidPid = '-'; Baglanti = 'Bluetooth'; Destek = 'dogrulandi'; Not = "Windows pil özelliği: %$b$(if ($c -ne $true) { ' (şu an bağlı değil)' })" }
        [void]$knownMacs.Add($mac)
    }
    elseif ($All -and -not $knownMacs.Contains($mac)) {
        $unknown["bt:$($d.InstanceId)"] = [pscustomobject]@{ Cihaz = [string]$d.FriendlyName; Uretici = 'Bluetooth'; VidPid = '-'; Baglanti = 'Bluetooth'; Sinif = 'Pilini Windows''a bildirmiyor'; Id = $d.InstanceId }
    }
}

$list = @($found.Values | Sort-Object Destek, Cihaz)
# Unknown entries that belong to an already recognised Bluetooth device (its other services) are not "other devices".
$other = @($unknown.GetEnumerator() | Where-Object {
        $id = [string]$_.Value.Id; -not ($knownMacs | Where-Object { $id -like "*$_*" })
    } | ForEach-Object { $_.Value } | Select-Object Cihaz, Uretici, VidPid, Baglanti, Sinif | Sort-Object Uretici, Cihaz)
$dumpLines = @()
if ($Dump) {
    $exe = Join-Path $root 'PilMonitor.exe'
    if (-not (Test-Path $exe)) { $dumpLines = @('PilMonitor.exe yok: önce install.ps1 çalıştırın.') }
    else {
        $out = Join-Path $env:TEMP ('pilmonitor-dump-' + [guid]::NewGuid().ToString('N') + '.txt')
        if (-not $Json) { Write-Host 'Pil okuması yapılıyor (~40 sn; cihazlarınız açık olsun, AirPods için kutu kapağını açın)...' }
        Start-Process $exe -ArgumentList '--dump', "`"$out`"" -Wait -WindowStyle Hidden
        if (Test-Path $out) { $dumpLines = @(Get-Content $out -Encoding UTF8); Remove-Item $out -ErrorAction SilentlyContinue }
        else { $dumpLines = @('Okuma çıktısı oluşmadı.') }
    }
}

if ($Json) {
    [pscustomobject]@{ tanilan = $list; okuma = $dumpLines; diger = $other } | ConvertTo-Json -Depth 4
}
else {
    if ($list.Count -eq 0) { Write-Host 'Desteklenen ya da tanınan bir cihaz bulunamadı.' }
    else { $list | Format-Table -AutoSize -Wrap | Out-String -Width 220 | Write-Host }
    if ($Dump) {
        Write-Host '--- PilMonitor okuması (ad, yüzde, şarj, bağlı, ayrıntı) ---'
        $dumpLines | ForEach-Object { Write-Host $_ }
    }
    if ($All) {
        Write-Host '--- Tanınmayan cihazlar (kablosuz olanları kullanıcıya sorun) ---'
        if ($other.Count -eq 0) { Write-Host '(yok)' } else { $other | Format-Table -AutoSize -Wrap | Out-String -Width 220 | Write-Host }
    }
}
