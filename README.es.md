# ![2332's Balatro XGP AI Agent CLI](docs/assets/2332s-balatro-xgp-ai-agent-cli.svg)

**Español**

[English](README.md) · [ZIP](https://github.com/ap2332/balatro_xgp_aiagent_cli/releases/latest) · [0.6.0 Catálogo, perfiles, nuevas partidas y cobro automático](README.md#goal-commands-in-060)

**PC Game Pass · Microsoft Store · Windows x64 · .NET Framework 4.8**

## Instalación y prueba

Extrae el archivo ZIP. Abre PowerShell en la carpeta extraída. Ejecuta los comandos siguientes en orden. La prueba no envía acciones al juego.

    .\Get-Client.ps1
    .\Test-Agent.ps1
    .\bal.exe schema

## Vista previa de una selección sin ejecutarla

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

Si vence el plazo, consulta la partida antes de repetir. request_id identifica respuestas y no evita duplicados.

## [ViGEmBus 1.22.0](https://github.com/nefarius/ViGEmBus/releases/tag/v1.22.0)

El modo en segundo plano requiere ViGEmBus, ya sin mantenimiento. Cierra Balatro antes de usar el lanzador. Este cambia temporalmente una variable de usuario y la restaura. Otras aplicaciones pueden recibir las pulsaciones.

El modo en segundo plano usa un mando virtual. No minimices el juego.

    .\Start-Background.ps1
    .\bal.exe --background json

Los comandos comparten el mando y se desconecta tras 5 minutos de inactividad. pad-status consulta el tiempo, pad-connect lo reinicia y pad-disconnect desconecta el mando.

[Agent CLI · JSONL](AGENT-GUIDE.md)

## Live

Los comandos directos leen la memoria del juego en tiempo real. state sigue leyendo el guardado. En JSON usa source live y su revisión.

```powershell
$s = .\bal.exe live | ConvertFrom-Json
$s | Select-Object phase, ante, round, score, target, hands_left, read_ms
$s.hand | Format-Table index, card, suit, highlighted
@{ op="state"; source="live" } | ConvertTo-Json -Compress | .\bal.exe json
```

## WGS
Lee partidas guardadas en WGS. Incluye contenido generado por IA. Los datos pueden ir por detrás de la pantalla y no indican la selección actual.

Vista previa de renovación en la tienda. Activa execute solo si la partida coincide y la ventana 16:9 está visible. Los comandos directos actúan de inmediato. No repitas una acción sin verificarla.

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
