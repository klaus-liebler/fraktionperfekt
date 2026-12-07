<#
.SYNOPSIS
  Stellt das Spiel „Grevens Gral der Demokratie“ eigenständig und ohne Anmeldung unter /grevensgral/ bereit.
.DESCRIPTION
  Packt src/FraktionPerfekt.Web/Spiel3d (rein statisch, alle Pfade relativ) mit dem Merkmal data-eigenstaendig
  (kein „Zurück zu FraktionPerfekt“), lädt es hoch und ruft server.sh mit sudo auf (fragt nach dem sudo-Passwort):
  Dateien nach /var/www/grevensgral, nginx-Einbindung <NGINX_APPS_D>/grevensgral.conf ohne Zugangspasswort.
  Ziel und Server-Vorgaben wie beim Ausrollen von FraktionPerfekt aus deploy\server\konfiguration.lokal.env
  (SERVER, NGINX_APPS_D, HOST; nicht im Repository); -Server überschreibt das Ziel.
.EXAMPLE
  .\deploy\grevensgral\deploy.ps1                  # bauen und ausrollen
  .\deploy\grevensgral\deploy.ps1 -NurPaket        # nur grevensgral.tar.gz bauen (zum Testen oder Kopieren)
  .\deploy\grevensgral\deploy.ps1 -Server admin@test.example.org   # einmalig ein anderes Ziel
#>
param(
    # SSH-Ziel benutzer@host bzw. Name aus .ssh\config (Standard: SERVER aus deploy\server\konfiguration.lokal.env)
    [string]$Server = "",
    [switch]$NurPaket
)
$ErrorActionPreference = "Stop"
$wurzel = Resolve-Path (Join-Path $PSScriptRoot "..\..")
$quelle = Join-Path $wurzel "src\FraktionPerfekt.Web\Spiel3d"
$bau = Join-Path ([IO.Path]::GetTempPath()) "grevensgral-bau"
$paket = Join-Path $PSScriptRoot "grevensgral.tar.gz"

# Vorgaben des eigenen Servers – dieselbe Datei wie für FraktionPerfekt selbst (webkern-Kit)
$lokal = @{}
$lokalPfad = Join-Path $wurzel "deploy\server\konfiguration.lokal.env"
if (Test-Path $lokalPfad) {
    [IO.File]::ReadAllLines($lokalPfad, [Text.Encoding]::UTF8) |
        ForEach-Object { if ($_ -match '^\s*([A-Z_]+)="([^"]*)"') { $lokal[$Matches[1]] = $Matches[2] } }
}
if (-not $Server) { $Server = $lokal["SERVER"] }
if (-not $Server -and -not $NurPaket) { throw "Ziel fehlt: SERVER=`"admin@host`" in deploy\server\konfiguration.lokal.env eintragen (nicht im Repository) oder -Server admin@host angeben." }
$optionen = @()
if ($lokal["NGINX_APPS_D"]) {
    if ($lokal["NGINX_APPS_D"] -notmatch '^/[A-Za-z0-9._/-]+$') { throw "NGINX_APPS_D: absoluter Pfad erwartet, nicht '$($lokal["NGINX_APPS_D"])'." }
    $optionen += "--apps-d", $lokal["NGINX_APPS_D"]
}
if ($lokal["HOST"]) {
    if ($lokal["HOST"] -notmatch '^[A-Za-z0-9.-]+$') { throw "HOST: Hostname erwartet, nicht '$($lokal["HOST"])'." }
    $optionen += "--host", $lokal["HOST"]
}

if (Test-Path $bau) { Remove-Item -Recurse -Force $bau }
Copy-Item -Recurse $quelle $bau
$index = Join-Path $bau "index.html"
$html = [IO.File]::ReadAllText($index) -replace '<html lang="de">', '<html lang="de" data-eigenstaendig>'
[IO.File]::WriteAllText($index, $html, (New-Object Text.UTF8Encoding $false))
tar -czf $paket -C $bau .
if ($LASTEXITCODE) { throw "tar fehlgeschlagen" }
Remove-Item -Recurse -Force $bau
Write-Host "Paket: $paket ($([math]::Round((Get-Item $paket).Length / 1MB, 1)) MB)"
if ($NurPaket) { return }

scp $paket (Join-Path $PSScriptRoot "server.sh") "${Server}:/tmp/"
if ($LASTEXITCODE) { throw "Hochladen fehlgeschlagen" }
ssh -t $Server "sed -i 's/\r$//' /tmp/server.sh && sudo bash /tmp/server.sh $($optionen -join ' '); rc=`$?; rm -f /tmp/server.sh; exit `$rc"
if ($LASTEXITCODE) { throw "Einspielen fehlgeschlagen" }
