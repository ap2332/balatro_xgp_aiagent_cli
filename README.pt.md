# ![2332's Balatro XGP AI Agent CLI](docs/assets/2332s-balatro-xgp-ai-agent-cli.svg)

**Português**

[English](README.md) · [ZIP](https://github.com/ap2332/balatro_xgp_aiagent_cli/releases/latest) · [0.6.0 Catálogo, perfis, novas partidas e recebimento automático](README.md#goal-commands-in-060)

**PC Game Pass · Microsoft Store · Windows x64 · .NET Framework 4.8**

## Instalação e teste

Extraia o arquivo ZIP. Abra o PowerShell na pasta extraída. Execute os comandos abaixo na ordem indicada. O teste não envia comandos ao jogo.

    .\Get-Client.ps1
    .\Test-Agent.ps1
    .\bal.exe schema

## Prévia da seleção sem executar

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

Se o tempo limite expirar, confira a partida antes de repetir. request_id associa respostas e não impede duplicações.

## [ViGEmBus 1.22.0](https://github.com/nefarius/ViGEmBus/releases/tag/v1.22.0)

O modo em segundo plano requer ViGEmBus, que não recebe mais manutenção. Feche o Balatro antes de executar o script. Ele altera temporariamente uma variável do usuário e a restaura. Outros aplicativos podem receber comandos.

O modo em segundo plano usa um controle virtual. Não minimize o jogo.

    .\Start-Background.ps1
    .\bal.exe --background json

O controle compartilhado se desconecta após 5 minutos de inatividade. pad-status mostra o tempo restante, pad-connect reinicia a contagem e pad-disconnect desconecta imediatamente.

[Agent CLI · JSONL](AGENT-GUIDE.md)

## Live

Os comandos diretos leem a memória do jogo. state lê o arquivo salvo. Em JSON, use a fonte live com a revisão correspondente.

```powershell
$s = .\bal.exe live | ConvertFrom-Json
$s | Select-Object phase, ante, round, score, target, hands_left, read_ms
$s.hand | Format-Table index, card, suit, highlighted
@{ op="state"; source="live" } | ConvertTo-Json -Compress | .\bal.exe json
```

## WGS
Lê partidas salvas no WGS. Inclui conteúdo gerado por IA. Os dados podem estar atrasados e não mostram a seleção atual.

Prévia da renovação da loja. Ative execute apenas se a partida corresponder e a janela 16:9 estiver visível. Os comandos diretos são imediatos. Confira antes de repetir.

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
