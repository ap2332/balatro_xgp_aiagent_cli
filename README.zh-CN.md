# ![2332's Balatro XGP AI Agent CLI](docs/assets/2332s-balatro-xgp-ai-agent-cli.svg)

**简体中文**

[English](README.md) · [ZIP](https://github.com/ap2332/balatro_xgp_aiagent_cli/releases/latest) · [0.6.0 图鉴、切换档案、新对局和自动结算](README.md#goal-commands-in-060)

**PC Game Pass · Microsoft Store · Windows x64 · .NET Framework 4.8**

## 安装与验证

解压 ZIP 文件。在解压后的目录打开 PowerShell。依次执行以下命令。测试不会操作游戏。

    .\Get-Client.ps1
    .\Test-Agent.ps1
    .\bal.exe schema

## 预览选牌，不执行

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

超时后先检查牌局。request_id 只能关联响应，不能防止重复出牌。

## [ViGEmBus 1.22.0](https://github.com/nefarius/ViGEmBus/releases/tag/v1.22.0)

后台模式需要已停止维护的 ViGEmBus。先关闭游戏，再运行启动器。它会临时设置用户环境变量并还原。其他程序也可能收到手柄输入。

后台模式使用虚拟手柄。请勿最小化游戏。

    .\Start-Background.ps1
    .\bal.exe --background json

多条命令共用同一个手柄。闲置 5 分钟后自动断开。pad-status 查询剩余时间，pad-connect 重置倒计时，pad-disconnect 立即断开。

[Agent CLI · JSONL](AGENT-GUIDE.md)

## Live

实时模式只读游戏内存，直接操作指令默认使用此模式。state 仍读取存档。JSON 操作请指定 source 为 live，并使用对应的 revision。

```powershell
$s = .\bal.exe live | ConvertFrom-Json
$s | Select-Object phase, ante, round, score, target, hands_left, read_ms
$s.hand | Format-Table index, card, suit, highlighted
@{ op="state"; source="live" } | ConvertTo-Json -Compress | .\bal.exe json
```

## WGS
直接读取 Microsoft Store WGS 存档，含 AI 生成内容。state 显示最新存档，runs 列出各局，full 返回原始字段。存档可能落后于画面，无法读取当前选牌。

以下预览商店刷新。仅当游戏与存档一致且 16:9 窗口完整可见时才将 execute 设为 true。直接操作命令会立即执行。超时请勿盲目重试。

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
