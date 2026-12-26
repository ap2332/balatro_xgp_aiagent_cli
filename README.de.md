# ![2332's Balatro XGP AI Agent CLI](docs/assets/2332s-balatro-xgp-ai-agent-cli.svg)

**Deutsch**

[English](README.md) · [ZIP](https://github.com/ap2332/balatro_xgp_aiagent_cli/releases/latest) · [0.6.0 Katalog, Profile, Spielstart und automatisches Kassieren](README.md#goal-commands-in-060)

**PC Game Pass · Microsoft Store · Windows x64 · .NET Framework 4.8**

## Installation und Test

Entpacke die ZIP-Datei. Öffne PowerShell im entpackten Ordner. Führe die folgenden Befehle nacheinander aus. Der Test sendet keine Eingaben an das Spiel.

    .\Get-Client.ps1
    .\Test-Agent.ps1
    .\bal.exe schema

## Kartenauswahl als Vorschau

```powershell
$read = @{ op = "live"; fields = @("phase", "hand", "score", "target") }
$r = $read | ConvertTo-Json -Compress | .\bal.exe json | ConvertFrom-Json
if (-not $r.ok) { throw $r.error }
$r.state.hand | Format-Table index, card, highlighted
if ($r.state.phase -eq "hand" -and $r.state.hand.Count -ge 2) {
    $preview = @{
        op = "select"
        source = "live"
        revision = $r.state.revision
        cards = @(1, 2)
        execute = $false
        fields = @("phase", "selected")
    }
    $preview | ConvertTo-Json -Compress | .\bal.exe json
}
```

Prüfe nach einem Timeout den Spielstand. request_id ordnet Antworten zu und verhindert keine Duplikate.

## [ViGEmBus 1.22.0](https://github.com/nefarius/ViGEmBus/releases/tag/v1.22.0)

Der Hintergrundmodus benötigt den eingestellten Treiber ViGEmBus. Schließe Balatro vor dem Start. Das Skript setzt eine Benutzervariable vorübergehend und stellt sie wieder her. Andere Apps können Eingaben empfangen.

Der Hintergrundmodus verwendet ein virtuelles Gamepad. Das Spiel nicht minimieren.

    .\Start-Background.ps1
    .\bal.exe --background json

Der gemeinsam genutzte Controller trennt sich nach 5 Minuten Inaktivität. pad-status zeigt die Restzeit, pad-connect setzt sie zurück und pad-disconnect trennt sofort.

[Agent CLI · JSONL](AGENT-GUIDE.md)

## Live

Direktbefehle lesen den laufenden Spielspeicher. state liest weiterhin den Spielstand. Verwende in JSON die Quelle live und deren Revision.

```powershell
$s = .\bal.exe live | ConvertFrom-Json
$s | Select-Object phase, ante, round, score, target, hands_left, read_ms
$s.hand | Format-Table index, card, suit, highlighted
@{ op="state"; source="live" } | ConvertTo-Json -Compress | .\bal.exe json
```

## WGS
Liest WGS-Spielstände. Enthält KI-generierte Inhalte. Der Spielstand kann verzögert sein und zeigt keine aktuelle Auswahl.

Vorschau für neue Shopangebote. Aktiviere execute nur bei passendem Spielstand und sichtbarem 16:9-Fenster. Direktbefehle wirken sofort. Vor einem erneuten Versuch den Zustand prüfen.

```powershell
.\bal.exe runs
$s = .\bal.exe state | ConvertFrom-Json
$s | Select-Object phase, ante, round, money, revision
$s.hand | Format-Table index, card, rank, suit
$s.shop | Format-Table index, name, cost
@{ op="reroll"; revision=$s.revision; execute=$false } |
  ConvertTo-Json -Compress | .\bal.exe json
```

[JSON API](README.md#interface) · Windows x64 · .NET Framework 4.8 · MIT-0 / 0BSD / CC0-1.0
