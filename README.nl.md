# ![2332's Balatro XGP AI Agent CLI](docs/assets/2332s-balatro-xgp-ai-agent-cli.svg)

**Nederlands**

[English](README.md) · [ZIP](https://github.com/ap2332/balatro_xgp_aiagent_cli/releases/latest) · [0.6.0 Catalogus, profielen, nieuwe spellen en automatisch innen](README.md#goal-commands-in-060)

**PC Game Pass · Microsoft Store · Windows x64 · .NET Framework 4.8**

## Installatie en test

Pak het ZIP-bestand uit. Open PowerShell in de uitgepakte map. Voer de volgende opdrachten achtereenvolgens uit. De test stuurt geen invoer naar het spel.

    .\Get-Client.ps1
    .\Test-Agent.ps1
    .\bal.exe schema

## Voorbeeld van een selectie zonder uitvoering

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

Controleer na een time-out eerst het spel. request_id koppelt antwoorden aan verzoeken en voorkomt geen dubbele acties.

## [ViGEmBus 1.22.0](https://github.com/nefarius/ViGEmBus/releases/tag/v1.22.0)

Voor de achtergrondmodus is de niet meer onderhouden driver ViGEmBus nodig. Sluit Balatro voordat je het script start. Het script wijzigt tijdelijk een gebruikersvariabele en herstelt deze daarna. Andere apps kunnen invoer ontvangen.

De achtergrondmodus gebruikt een virtuele controller. Minimaliseer het spel niet.

    .\Start-Background.ps1
    .\bal.exe --background json

De gedeelde controller verbreekt de verbinding na 5 minuten inactiviteit. pad-status toont de resterende tijd, pad-connect herstart de timer en pad-disconnect verbreekt de verbinding direct.

[Agent CLI · JSONL](AGENT-GUIDE.md)

## Live

Directe opdrachten lezen het spelgeheugen. state leest het opgeslagen spel. Gebruik in JSON de bron live en de bijbehorende revisie.

```powershell
$s = .\bal.exe live | ConvertFrom-Json
$s | Select-Object phase, ante, round, score, target, hands_left, read_ms
$s.hand | Format-Table index, card, suit, highlighted
@{ op="state"; source="live" } | ConvertTo-Json -Compress | .\bal.exe json
```

## WGS
Leest opgeslagen WGS-spellen. Bevat AI-gegenereerde inhoud. Gegevens kunnen achterlopen en tonen geen actuele selectie.

Voorbeeld van winkelvernieuwing. Zet execute alleen aan bij een overeenkomende spelstatus en zichtbaar 16:9-venster. Directe opdrachten werken meteen. Controleer de status voor je opnieuw probeert.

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
