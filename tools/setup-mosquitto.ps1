#Requires -RunAsAdministrator
<#
  Cau hinh Mosquitto tren may moi de ESP32 ket noi duoc.
  Chay bang PowerShell quyen Administrator:
    powershell -ExecutionPolicy Bypass -File tools\setup-mosquitto.ps1
  Chay lai nhieu lan van an toan: buoc nao da lam roi thi bo qua.
#>

$ErrorActionPreference = "Stop"
$thuMuc = "C:\Program Files\mosquitto"
$exe    = Join-Path $thuMuc "mosquitto.exe"
$conf   = Join-Path $thuMuc "mosquitto.conf"
$cong   = 1883

# 1. Cai Mosquitto neu chua co
if (-not (Test-Path $exe)) {
    Write-Host "[1] Chua co Mosquitto, cai bang winget..."
    winget install -e --id EclipseFoundation.Mosquitto
    if (-not (Test-Path $exe)) {
        Write-Host "Cai khong thanh cong. Tai ban Windows o https://mosquitto.org/download/ roi chay lai script." -ForegroundColor Red
        exit 1
    }
} else {
    Write-Host "[1] Da co Mosquitto."
}

# 2. Them listener 1883 va allow_anonymous vao mosquitto.conf
$noiDung = if (Test-Path $conf) { Get-Content $conf } else { @() }
$coListener = $noiDung -match "^\s*listener\s+$cong\b"
$coAnon     = $noiDung -match "^\s*allow_anonymous\s+true\b"
if ($noiDung -match "^\s*allow_anonymous\s+false\b") {
    Write-Host "[2] Canh bao: conf dang co 'allow_anonymous false'. Hay xoa dong do roi chay lai." -ForegroundColor Yellow
}
if (-not $coListener -or -not $coAnon) {
    if (Test-Path $conf) { Copy-Item $conf "$conf.bak" -Force }
    $them = @("", "# Them boi tools/setup-mosquitto.ps1")
    if (-not $coListener) { $them += "listener $cong" }
    if (-not $coAnon)     { $them += "allow_anonymous true" }
    Add-Content -Path $conf -Value $them -Encoding ascii
    Write-Host "[2] Da sua mosquitto.conf (ban cu: mosquitto.conf.bak)."
} else {
    Write-Host "[2] mosquitto.conf da dung."
}

# 3. Mo tuong lua cong 1883
if (-not (Get-NetFirewallRule -DisplayName "Mosquitto MQTT" -ErrorAction SilentlyContinue)) {
    New-NetFirewallRule -DisplayName "Mosquitto MQTT" -Direction Inbound -Protocol TCP -LocalPort $cong -Action Allow | Out-Null
    Write-Host "[3] Da mo tuong lua cong $cong."
} else {
    Write-Host "[3] Tuong lua da mo cong $cong."
}

$public = Get-NetConnectionProfile | Where-Object NetworkCategory -eq "Public"
foreach ($p in $public) {
    Write-Host "    Canh bao: mang '$($p.Name)' dang de Public. Doi sang Private trong Settings > Network." -ForegroundColor Yellow
}

# 4. Chay service va khoi dong lai de nhan conf moi
$sv = Get-Service mosquitto -ErrorAction SilentlyContinue
if (-not $sv) {
    & $exe install
    $sv = Get-Service mosquitto
}
Set-Service mosquitto -StartupType Automatic
if ($sv.Status -eq "Running") { Restart-Service mosquitto } else { Start-Service mosquitto }
Start-Sleep -Seconds 1

$nghe = Get-NetTCPConnection -LocalPort $cong -State Listen -ErrorAction SilentlyContinue
if ($nghe) {
    Write-Host "[4] Broker dang chay, nghe cong $cong." -ForegroundColor Green
} else {
    Write-Host "[4] Broker chua nghe cong $cong. Thu chay tay de xem loi:" -ForegroundColor Red
    Write-Host "    Stop-Service mosquitto; & `"$exe`" -c `"$conf`" -v"
    exit 1
}

# 5. In IP cua may de dien vao ESP32 (MQTT_BROKER_IP hoac man Ket noi qua USB)
Write-Host ""
Write-Host "IP may nay (chon IP cung mang Wi-Fi voi ESP32):"
Get-NetIPAddress -AddressFamily IPv4 |
    Where-Object { $_.IPAddress -ne "127.0.0.1" -and $_.IPAddress -notlike "169.254.*" } |
    ForEach-Object { Write-Host "    $($_.IPAddress)  ($($_.InterfaceAlias))" }

Write-Host ""
Write-Host "Thu nhanh (2 cua so PowerShell thuong):"
Write-Host "    & `"$thuMuc\mosquitto_sub.exe`" -h localhost -t `"home/#`" -v"
Write-Host "    & `"$thuMuc\mosquitto_pub.exe`" -h localhost -t `"home/test`" -m `"hello`""
