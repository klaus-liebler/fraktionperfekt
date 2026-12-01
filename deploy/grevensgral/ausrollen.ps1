<#
.SYNOPSIS
  Stellt das Spiel „Grevens Gral der Demokratie“ eigenständig und ohne Anmeldung unter /grevensgral/ bereit.
.DESCRIPTION
  Packt src/FraktionPerfekt.Web/Spiel3d (rein statisch, alle Pfade relativ) mit dem Merkmal data-eigenstaendig
  (kein „Zurück zu FraktionPerfekt“), lädt es hoch und ruft server.sh mit sudo auf (fragt nach dem sudo-Passwort):
  Dateien nach /var/www/grevensgral, nginx-Einbindung /etc/nginx/liebler.d/grevensgral.conf ohne Zugangspasswort.
.EXAMPLE
  .\deploy\grevensgral\ausrollen.ps1 -Server liebler
  .\deploy\grevensgral\ausrollen.ps1 -NurPaket     # nur grevensgral.tar.gz bauen (zum Testen oder Kopieren)
#>
param([string]$Server = "liebler", [switch]$NurPaket)
$ErrorActionPreference = "Stop"
$wurzel = Resolve-Path (Join-Path $PSScriptRoot "..\..")
$quelle = Join-Path $wurzel "src\FraktionPerfekt.Web\Spiel3d"
$bau = Join-Path ([IO.Path]::GetTempPath()) "grevensgral-bau"
$paket = Join-Path $PSScriptRoot "grevensgral.tar.gz"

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
ssh -t $Server "sed -i 's/\r$//' /tmp/server.sh && sudo bash /tmp/server.sh; rm -f /tmp/server.sh"
if ($LASTEXITCODE) { throw "Einspielen fehlgeschlagen" }
