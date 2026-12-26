# ![2332's Balatro XGP AI Agent CLI](docs/assets/2332s-balatro-xgp-ai-agent-cli.svg)

**Русский**

[English](README.md) · [ZIP](https://github.com/ap2332/balatro_xgp_aiagent_cli/releases/latest) · [0.6.0 Каталог, профили, новая игра и автоматическое получение награды](README.md#goal-commands-in-060)

**PC Game Pass · Microsoft Store · Windows x64 · .NET Framework 4.8**

## Установка и проверка

Распакуйте ZIP-архив. Откройте PowerShell в распакованной папке. Выполните следующие команды по очереди. Проверка не отправляет команды в игру.

    .\Get-Client.ps1
    .\Test-Agent.ps1
    .\bal.exe schema

## Предпросмотр выбора карт без выполнения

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

После тайм-аута проверьте состояние партии. request_id связывает запрос с ответом и не предотвращает повторы.

## [ViGEmBus 1.22.0](https://github.com/nefarius/ViGEmBus/releases/tag/v1.22.0)

Для фонового режима нужен драйвер ViGEmBus, поддержка которого прекращена. Закройте игру перед запуском скрипта. Скрипт временно меняет переменную окружения пользователя и восстанавливает её. Другие приложения могут получать ввод.

В фоновом режиме используется виртуальный геймпад. Не сворачивайте игру.

    .\Start-Background.ps1
    .\bal.exe --background json

Общий контроллер отключается через 5 минут бездействия. pad-status показывает оставшееся время, pad-connect сбрасывает таймер, pad-disconnect отключает устройство сразу.

[Agent CLI · JSONL](AGENT-GUIDE.md)

## Live

Прямые команды читают память игры. state читает сохранение. Для JSON используйте источник live и соответствующую ревизию.

```powershell
$s = .\bal.exe live | ConvertFrom-Json
$s | Select-Object phase, ante, round, score, target, hands_left, read_ms
$s.hand | Format-Table index, card, suit, highlighted
@{ op="state"; source="live" } | ConvertTo-Json -Compress | .\bal.exe json
```

## WGS
Читает сохранения WGS. Содержит материалы, созданные ИИ. Данные могут отставать и не показывают текущее выделение.

Предпросмотр обновления магазина. Включайте execute только при совпадении состояния и видимом окне 16:9. Прямые команды выполняются сразу. Проверяйте результат перед повтором.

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
