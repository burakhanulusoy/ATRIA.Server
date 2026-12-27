# Docker'da calisan Atria'yi kapatmadan gunceller: API'ler ayni anda degil, sirayla yenilenir (rolling update).
# Kullanim (ana klasorde):   .\scripts\update-docker.ps1
# Ilk acilis icin degil; once "docker compose up -d --build" ile acilmis olmali.
#
# Not: Windows PowerShell 5.1 bu dosyadaki Turkce harfleri bozabilir, bu yuzden yazilar Turkce harfsizdir.

$root = Split-Path $PSScriptRoot -Parent
$file = Join-Path $root 'docker-compose.yml'

function Invoke-Compose([string] $title, [string[]] $arguments) {
    Write-Host "`n$title" -ForegroundColor Cyan
    docker compose -f $file @arguments

    # Hata olursa burada durulur: sirasi gelmeyen API eski surumle calismaya devam eder
    if ($LASTEXITCODE -ne 0) { throw "$title basarisiz. Yukaridaki hataya bak." }
}

Invoke-Compose '1/5 Yeni image uretiliyor' @('build', 'migrate', 'gateway')
Invoke-Compose '2/5 Tablolar guncelleniyor' @('run', '--rm', 'migrate')
Invoke-Compose '3/5 API 1 yenileniyor' @('up', '-d', '--no-deps', '--wait', 'api-1')

# Yonlendirici API'leri 5 saniyede bir kontrol eder: API 2 kapanmadan once API 1'in geri geldigini gorsun
Start-Sleep -Seconds 10

Invoke-Compose '4/5 API 2 yenileniyor' @('up', '-d', '--no-deps', '--wait', 'api-2')
Invoke-Compose '5/5 Yonlendirici kontrol ediliyor' @('up', '-d', '--no-deps', '--wait', 'gateway')

Write-Host "`nGuncelleme bitti: http://localhost:8080" -ForegroundColor Green