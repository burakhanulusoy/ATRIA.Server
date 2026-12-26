# Atria'yi iki API ve yonlendiriciyle acar. SADECE GELISTIRME icin.
# Kullanim (proje klasorunde):   .\scripts\start-dev.ps1
# Kapatmak icin: acilan uc pencereyi kapat.
#
# Not: Windows PowerShell 5.1 bu dosyadaki Turkce harfleri bozabilir, bu yuzden yazilar Turkce harfsizdir.

$ErrorActionPreference = 'Stop'

$root    = Split-Path $PSScriptRoot -Parent
$api     = Join-Path $root 'Presentation\ATRIA.API'
$gateway = Join-Path $root 'Presentation\ATRIA.Gateway'

function Test-Port([int] $port) {
    return [bool](Get-NetTCPConnection -LocalPort $port -State Listen -ErrorAction SilentlyContinue)
}

# Programi kendi penceresinde acar ve dinlemeye baslayana kadar bekler (en fazla 90 saniye)
function Start-Project([string] $title, [string] $folder, [string] $launchProfile, [int] $port) {
    Write-Host "$title aciliyor..."
    $command = "`$Host.UI.RawUI.WindowTitle = '$title'; dotnet run --no-build --launch-profile $launchProfile"
    Start-Process powershell -WorkingDirectory $folder -ArgumentList '-NoExit', '-Command', $command

    $deadline = (Get-Date).AddSeconds(90)
    while (-not (Test-Port $port)) {
        if ((Get-Date) -gt $deadline) {
            throw "$title 90 saniyede acilmadi. Penceresindeki hataya bak."
        }

        Start-Sleep -Seconds 1
    }
}

# 1) Kapilar bos mu? Visual Studio'da acik kalan API hem kapiyi tutar hem derlemeyi engeller.
foreach ($port in 5125, 5126, 5200) {
    if (Test-Port $port) {
        throw "$port numarali kapi kullaniliyor. Acik API ve yonlendirici pencerelerini kapatip tekrar dene."
    }
}

# 2) Redis
docker compose -f (Join-Path $root 'deploy\redis\docker-compose.yml') up -d
if ($LASTEXITCODE -ne 0) { throw 'Redis acilamadi. Docker Desktop calisiyor mu?' }

# 3) Derleme bir kez yapilir, pencereler hazir dosyalari calistirir
dotnet build (Join-Path $root 'ATRIA.Server.slnx') --nologo --verbosity quiet
if ($LASTEXITCODE -ne 0) { throw 'Derleme basarisiz. Yukaridaki hatalara bak.' }

# 4) Sirayla: 2. API acilirken 1. API hazir olsun (acilistaki ornek veri iki kez yazilmasin)
Start-Project 'Atria API 1' $api 'https' 5125
Start-Project 'Atria API 2' $api 'https-2' 5126
Start-Project 'Atria Gateway' $gateway 'https' 5200

Write-Host ''
Write-Host 'Atria hazir. Tek adres: https://localhost:7200  (ngrok icin: http://localhost:5200)' -ForegroundColor Green