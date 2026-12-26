# ![2332's Balatro XGP AI Agent CLI](docs/assets/2332s-balatro-xgp-ai-agent-cli.svg)

**Français**

[English](README.md) · [ZIP](https://github.com/ap2332/balatro_xgp_aiagent_cli/releases/latest) · [0.6.0 Catalogue, profils, nouvelle partie et encaissement automatique](README.md#goal-commands-in-060)

**PC Game Pass · Microsoft Store · Windows x64 · .NET Framework 4.8**

## Installation et test

Extrayez le fichier ZIP. Ouvrez PowerShell dans le dossier extrait. Exécutez les commandes ci-dessous dans l’ordre. Le test n’agit pas sur le jeu.

    .\Get-Client.ps1
    .\Test-Agent.ps1
    .\bal.exe schema

## Prévisualiser une sélection sans la jouer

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

En cas de délai dépassé, vérifiez la partie avant de réessayer. request_id associe les réponses sans empêcher les doublons.

## [ViGEmBus 1.22.0](https://github.com/nefarius/ViGEmBus/releases/tag/v1.22.0)

Le mode en arrière-plan nécessite ViGEmBus, qui n’est plus maintenu. Fermez Balatro avant de lancer le script. Celui-ci modifie temporairement une variable utilisateur, puis la rétablit. D’autres applications peuvent recevoir les commandes.

Le mode en arrière-plan utilise une manette virtuelle. Ne réduisez pas le jeu.

    .\Start-Background.ps1
    .\bal.exe --background json

Les commandes partagent la manette pendant 5 minutes après la dernière action. pad-status affiche le temps restant, pad-connect relance le délai et pad-disconnect déconnecte la manette.

[Agent CLI · JSONL](AGENT-GUIDE.md)

## Live

Les commandes directes lisent la mémoire du jeu. state lit toujours la sauvegarde. En JSON, utilisez la source live avec sa révision.

```powershell
$s = .\bal.exe live | ConvertFrom-Json
$s | Select-Object phase, ante, round, score, target, hands_left, read_ms
$s.hand | Format-Table index, card, suit, highlighted
@{ op="state"; source="live" } | ConvertTo-Json -Compress | .\bal.exe json
```

## WGS
Lit les sauvegardes WGS. Contient du contenu généré par IA. Les données peuvent être en retard et ne montrent pas la sélection actuelle.

Aperçu du renouvellement en boutique. Activez execute uniquement si la partie correspond et si la fenêtre 16:9 est visible. Les commandes directes agissent immédiatement. Vérifiez avant de réessayer.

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
