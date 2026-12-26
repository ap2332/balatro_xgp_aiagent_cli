# ![2332's Balatro XGP AI Agent CLI](docs/assets/2332s-balatro-xgp-ai-agent-cli.svg)

**Italiano**

[English](README.md) · [ZIP](https://github.com/ap2332/balatro_xgp_aiagent_cli/releases/latest) · [0.6.0 Catalogo, profili, nuova partita e riscossione automatica](README.md#goal-commands-in-060)

**PC Game Pass · Microsoft Store · Windows x64 · .NET Framework 4.8**

## Installazione e test

Estrai il file ZIP. Apri PowerShell nella cartella estratta. Esegui i comandi seguenti in ordine. Il test non invia comandi al gioco.

    .\Get-Client.ps1
    .\Test-Agent.ps1
    .\bal.exe schema

## Anteprima della selezione senza esecuzione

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

Dopo un timeout verifica la partita. request_id associa le risposte e non impedisce i duplicati.

## [ViGEmBus 1.22.0](https://github.com/nefarius/ViGEmBus/releases/tag/v1.22.0)

La modalità in background richiede ViGEmBus, non più mantenuto. Chiudi Balatro prima di avviare lo script. Lo script modifica temporaneamente una variabile utente e la ripristina. Altre app possono ricevere i comandi.

La modalità in background usa un controller virtuale. Non ridurre il gioco a icona.

    .\Start-Background.ps1
    .\bal.exe --background json

Il controller condiviso si disconnette dopo 5 minuti di inattività. pad-status mostra il tempo residuo, pad-connect lo reimposta e pad-disconnect disconnette subito.

[Agent CLI · JSONL](AGENT-GUIDE.md)

## Live

I comandi diretti leggono la memoria del gioco. state legge il salvataggio. In JSON usa la sorgente live con la sua revisione.

```powershell
$s = .\bal.exe live | ConvertFrom-Json
$s | Select-Object phase, ante, round, score, target, hands_left, read_ms
$s.hand | Format-Table index, card, suit, highlighted
@{ op="state"; source="live" } | ConvertTo-Json -Compress | .\bal.exe json
```

## WGS
Legge i salvataggi WGS. Include contenuti generati da IA. I dati possono essere in ritardo e non mostrano la selezione attuale.

Anteprima del rinnovo del negozio. Attiva execute solo se la partita corrisponde e la finestra 16:9 è visibile. I comandi diretti sono immediati. Verifica prima di riprovare.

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
