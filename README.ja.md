# ![2332's Balatro XGP AI Agent CLI](docs/assets/2332s-balatro-xgp-ai-agent-cli.svg)

**日本語**

[English](README.md) · [ZIP](https://github.com/ap2332/balatro_xgp_aiagent_cli/releases/latest) · [0.6.0 図鑑、プロフィール切替、新規ラン、自動精算](README.md#goal-commands-in-060)

**PC Game Pass · Microsoft Store · Windows x64 · .NET Framework 4.8**

## インストールと確認

ZIP ファイルを展開します。展開先のフォルダーで PowerShell を開きます。次のコマンドを順に実行してください。テスト中にゲーム操作は行いません。

    .\Get-Client.ps1
    .\Test-Agent.ps1
    .\bal.exe schema

## カード選択のプレビュー（実行なし）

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

タイムアウト時は再送前に状態を確認してください。request_id は応答の照合用で、重複実行を防ぎません。

## [ViGEmBus 1.22.0](https://github.com/nefarius/ViGEmBus/releases/tag/v1.22.0)

バックグラウンド操作には保守が終了した ViGEmBus が必要です。ゲームを閉じてから起動スクリプトを実行してください。ユーザー環境変数を一時変更し、元に戻します。他のアプリにも入力が届く場合があります。

バックグラウンド操作には仮想ゲームパッドを使います。ゲームを最小化しないでください。

    .\Start-Background.ps1
    .\bal.exe --background json

コマンド間でコントローラーを共有し、5 分間操作がないと切断します。pad-status で残り時間を確認し、pad-connect で延長、pad-disconnect で即時切断できます。

[Agent CLI · JSONL](AGENT-GUIDE.md)

## Live

直接コマンドはゲームのメモリを読み取ります。state はセーブデータを参照します。JSON では source に live を指定し、対応する revision を使います。

```powershell
$s = .\bal.exe live | ConvertFrom-Json
$s | Select-Object phase, ante, round, score, target, hands_left, read_ms
$s.hand | Format-Table index, card, suit, highlighted
@{ op="state"; source="live" } | ConvertTo-Json -Compress | .\bal.exe json
```

## WGS
WGS のセーブデータを読み取ります。AI 生成コンテンツを含みます。保存内容には遅延があり、現在の選択は取得できません。

ショップ更新のプレビューです。保存内容がゲームと一致し、16:9 画面全体が見える場合のみ execute を有効にしてください。直接コマンドは即時実行されます。再試行前に状態を確認してください。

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
