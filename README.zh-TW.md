# ![2332's Balatro XGP AI Agent CLI](docs/assets/2332s-balatro-xgp-ai-agent-cli.svg)

[English](README.md) · [下載最新版](https://github.com/ap2332/balatro_xgp_aiagent_cli/releases/latest) · [Agent 操作指南](AGENT-GUIDE.md) · [JSONL 指令表](README.md#interface) · [0.6.0 圖鑑、切換個人檔案、開新局與自動收款](README.md#goal-commands-in-060)

本工具適用於 Windows x64 上的 **PC Game Pass 與 Microsoft Store 版 Balatro**。AI Agent 可直接讀取手牌、分數、小丑牌和商店商品。先預覽操作，再送出指令。這些操作無須擷取畫面辨識。

| 想做什麼 | 指令 | 注意事項 |
|---|---|---|
| 查詢指令與參數 | `bal.exe schema` | 回傳機器可讀的操作清單與範例 |
| 讀取即時牌局 | `bal.exe live` | 唯讀遊戲記憶體，不修改遊戲或強制存檔 |
| 離線查詢進度 | `bal.exe state` | 取各設定檔中最新的 WGS 存檔，可能落後畫面 |
| 背景操作 | `bal.exe --background json` | 使用虛擬手把，不移動系統滑鼠 |

## 安裝與測試

在已安裝 .NET Framework 4.8 的 Windows x64 電腦解壓縮 Release ZIP，從該資料夾開啟 PowerShell。第一行會下載 [ViGEm 用戶端](https://www.nuget.org/packages/Nefarius.ViGEm.Client/1.21.256) 並核對 DLL 雜湊值。若使用原始碼，請在第一行之後執行 `.\build.cmd`。

```powershell
.\Get-Client.ps1
.\Test-Agent.ps1
.\bal.exe schema
```

測試成功會回傳 `"ok":true`。測試不需要開啟遊戲，也不會送出按鍵。

## 先讀牌，再預覽

在遊戲中打開手牌。以下範例只查詢需要的欄位，並在手牌足夠時預覽選取左邊兩張牌。**不會實際選牌或出牌。**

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

JSON 動作預設只預覽。確認牌局與操作後，才把 `execute` 改為 `$true`。**直接下達出牌、棄牌等指令會立即執行。** 一般滑鼠模式會切換前景並移動游標，遊戲視窗須為 16:9、至少 960×540 且未被遮擋。

## 背景手把模式

需要另裝已停止維護的第三方驅動 [ViGEmBus 1.22.0](https://github.com/nefarius/ViGEmBus/releases/tag/v1.22.0)。虛擬 Xbox 360 手把可能同時影響其他支援手把的程式。

先關閉 Balatro，再執行下列指令。啟動器會暫時設定目前使用者的 `SDL_JOYSTICK_ALLOW_BACKGROUND_EVENTS`，完成後還原。請讓腳本執行完畢，期間新啟動的其他 SDL 程式也可能讀到這個值。遊戲可以被其他視窗遮住，請勿最小化。

```powershell
.\Start-Background.ps1
.\bal.exe --background input-info
.\bal.exe --background json
```

最後一行會等待 JSONL 輸入。每行一個請求，可先貼上這行檢查焦點。

```json
{"op":"live","fields":["phase","focus_area","focus_index","focus_button","selected","shortcuts"]}
```

背景指令請查 `schema` 的 `background_actions`，失敗時不會改用滑鼠。牌位從左到右由 1 開始編號。需要中斷時按住 Esc，之後重新確認已選手牌。

同一個 Windows 使用者工作階段內的指令共用一支手把。**閒置 5 分鐘後自動斷線**，下次操作會重新連線。結束 JSONL 輸入只會結束讀取程序。

| 指令 | 功能 |
|---|---|
| `bal.exe pad-status` | 查詢剩餘毫秒數，不延長倒數 |
| `bal.exe pad-connect` | 連線或重設倒數，不按任何按鍵 |
| `bal.exe pad-disconnect` | 立即斷線，保留驅動 |

## Agent 如何判斷結果

- 一般 JSON 模式預設讀 WGS，背景 JSON 模式預設讀即時資料。操作時請沿用同一來源的最新 `revision`。
- `preview` 表示未送出輸入。`input_sent` 只表示已送出。即使回傳 `live_changed`，也要核對手牌、分數或次數。
- 收到 `STALE_REVISION` 或 `LIVE_STATE_UNAVAILABLE` 時，重新讀取並判斷下一步。遊戲更新可能造成即時讀取失效。
- 收到 `INPUT_UNCERTAIN`、`UNCONFIRMED` 或遺失回應時，先查當下狀態。**請勿直接重送，`request_id` 只用來配對回應，無法防止重複出牌。**
- 結束碼 0 表示成功，1 表示錯誤，2 表示未確認。串流取最高值，仍須逐行核對。
- `full` 可能包含種子及尚未抽到的牌，請勿公開原始輸出。

由 ap2332 與 Codex 共同製作，含 AI 生成內容。不含遊戲素材。授權可擇一使用 [MIT-0](LICENSE-mit-0.md)、[0BSD](LICENSE-0bsd.md) 或 [CC0](LICENSE-cc0.md)。

## 0.6.0 操作範例

執行 `bal.exe catalog` 讀取遊戲圖鑑。執行 `bal.exe live` 查看當前牌局。每張牌都有強化效果 `enhancement`、封蠟章 `seal` 和版本 `edition` 欄位。沒有對應效果時會回傳 null。

以下各例都要加上 `bal.exe --background`。指令會立即執行，**新局與挑戰可能覆蓋該檔案目前的牌局**。新局前請核對 `profile`，本工具不提供刪除個人檔案指令。

- `main-menu` 回主選單，`profile 3` 在主選單切到 P3，`continue` 繼續牌局。
- `new-menu` 開啟新局設定。`new-run 3 b_red 1 TEST1234` 在 P3 開紅色牌組白注，省略種子可隨機開局。
- `challenge 3 1` 在 P3 開第 1 個挑戰，需要遊戲內已解鎖。高賭注與挑戰開局仍待實測。
- `blind` 接受目前選取的盲注，`next` 離開商店，`reroll` 重抽。
- `use 1 1,2` 選取手牌 1、2，再使用第一張消耗牌。省略手牌位置會保留既有選取。
- `play` 過關後預設自動收款並回傳商店。JSONL 可設 `"auto_cashout":false` 停在結算。若回傳未確認，先重讀狀態再決定下一步。

## 0.6.1 焦點恢復

`bal.exe --background focus-blind` 只移動焦點。`bal.exe --background blind` 自動找回焦點後確認一次。連續 4 步無變化或累計 8 步仍失敗就停止。相同失敗狀態會冷卻 30 秒。遇到 `SANDBOX_RESTRICTED` 表示權限受限，遊戲是否執行仍未知。
