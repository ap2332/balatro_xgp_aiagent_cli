# ![2332's Balatro XGP AI Agent CLI](docs/assets/2332s-balatro-xgp-ai-agent-cli.svg)

[繁體中文](README.zh-TW.md) · [简体中文](README.zh-CN.md) · [Español](README.es.md) · [Deutsch](README.de.md) · [日本語](README.ja.md) · [한국어](README.ko.md) · [Français](README.fr.md) · [Português](README.pt.md) · [Русский](README.ru.md) · [Italiano](README.it.md) · [Nederlands](README.nl.md)

[Download the latest release](https://github.com/ap2332/balatro_xgp_aiagent_cli/releases/latest) · [Agent guide](AGENT-GUIDE.md) · [JSONL interface](#interface)

This command-line tool for Windows x64 supports **Balatro on PC Game Pass and the Microsoft Store**. An agent can read hands, scores, jokers, and shop offers as JSON. The agent can preview a move before it sends input. The agent can then check the result without screenshots.

| Goal | Command | Effect |
|---|---|---|
| Discover operations | `bal.exe schema` | Prints argument requirements and examples |
| Inspect the running game | `bal.exe live` | Reads the game process without writing memory |
| Read a saved run | `bal.exe state` | Loads the latest local WGS checkpoint across profiles |
| Automate in the background | `bal.exe --background json` | Accepts JSON Lines and uses a virtual gamepad for input |

## Install and verify

1. Use Windows x64 with .NET Framework 4.8. Extract the release ZIP. Open PowerShell in the extracted folder.
2. Run the commands below in sequence. The first command downloads [ViGEm Client 1.21.256](https://www.nuget.org/packages/Nefarius.ViGEm.Client/1.21.256). It checks the DLL hash. The client library is separate from the system driver.
3. Check that the tests return `ok: true`. They need no running game and send no input.

```powershell
.\Get-Client.ps1
.\Test-Agent.ps1
.\bal.exe schema
```

To build from source, run `.\build.cmd` after downloading the client and before running the tests.

## Read a hand and preview a move

Start the game. Open a hand. This example reads only the requested fields plus source, live and revision. It previews the first two cards when available. **It sends no input.**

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

Replace `$false` with `$true` only after checking the proposed action and the current run. **Direct gameplay commands execute immediately.** Without `--background`, the CLI can focus the game and move the system pointer. Mouse commands expect an unobstructed 16:9 window at least 960×540.

## Background gamepad mode

For this mode, review the requirements for [ViGEmBus 1.22.0](https://github.com/nefarius/ViGEmBus/releases/tag/v1.22.0), a retired third-party Windows driver. Install the driver. Virtual Xbox 360 input is visible to other controller-aware apps.

Close Balatro. Run the launcher. Wait for the launcher to complete. It temporarily sets `SDL_JOYSTICK_ALLOW_BACKGROUND_EVENTS` for the current user and restores the previous value. Other SDL apps started during that interval can inherit it. Keep Balatro behind other windows without minimizing it.

```powershell
.\Start-Background.ps1
.\bal.exe --background input-info
.\bal.exe --background json
```

Send one request per line. Start with `{"op":"live","fields":["phase","focus_area","focus_index","focus_button","selected","shortcuts"]}`. Check focus before sending a button. Hold Escape to stop the operation between taps. Check the selection again after an interruption.

See `schema.background_actions` for supported operations. Background mode does not use the mouse as an alternative input method. Keep the JSONL process open to reuse the live reader. Separate CLI calls share one virtual controller per Windows user and session. **After five minutes of inactivity the controller disconnects automatically.** The next controller action reconnects it.

| Command | Behavior |
|---|---|
| `bal.exe pad-status` | Check remaining milliseconds without extending the timeout |
| `bal.exe pad-connect` | Connect or reset the timer without pressing a button |
| `bal.exe pad-disconnect` | Release the controller immediately, leaving the driver installed |

## Goal commands in 0.6.0

Use `bal.exe catalog` to read the running game's card definitions, decks, editions, seals, boosters, vouchers, tags, blinds and challenge IDs. Use `live` for the current inventory, hand, shop, owned vouchers and active tags. Card entries include `enhancement`, `edition`, `seal` and `ability`. Missing modifiers are null. Use numeric configuration values when available. These values are preferred to legacy effect labels.

Each example below is an independent command after `bal.exe --background`. Direct commands execute immediately. **Starting a run or challenge can replace the active run on that profile.** The requested profile must already be active. There is no profile deletion command.

| Command | Result |
|---|---|
| `main-menu` | Return to the title screen |
| `profile 3` | Load an existing profile from the title screen |
| `continue` | Resume a saved game from the title screen |
| `new-menu` | Open new run setup without starting |
| `new-run 3 b_red 1 TEST1234` | Start on profile 3 with the Red Deck at White Stake. Omit the seed for a random run |
| `challenge 3 1` | Start challenge 1 if unlocked on profile 3 |
| `blind`, `cashout`, `next`, `reroll` | Accept the focused blind, collect winnings, leave the shop or reroll |
| `use 1 1,2` | Select hand positions 1 and 2, then use consumable 1. Omit targets to keep the selection |

Background `play` automatically collects ordinary round payouts and returns the shop, score and target. Set `"auto_cashout":false` in JSONL to stop at the payout. Inspect live state on any unconfirmed result. Navigation relies on game focus and unlocked choices. Profile switching, seeded Red Deck at White Stake and targeted Tarot use were tested. Challenge start and higher stakes still need live verification.


## Controller focus in 0.6.1

Use **bal.exe --background focus-blind** to restore focus without starting the round. Background **blind** restores focus automatically. See [recovery limits and sandbox errors](AGENT-GUIDE.md#blind-selection-in-061).

## Interface

Use `bal.exe json` for a stream of requests and responses on stdin and stdout. Plain JSON mode defaults to WGS. Background JSON defaults to live state. Specify `source` explicitly for automation. Use a fresh revision from the same source for actions and waits.

| Operation | Input |
|---|---|
| `schema`, `live`, `state`, `inspect`, `runs`, `full` | Queries. Use `fields` on a single state to reduce output |
| `wait` | `revision` and optional `timeout_ms` up to 60000 |
| `select`, `play`, `discard` | `cards` with 1–5 unique positions numbered from 1 on the left |
| `pad` | `button` from the schema, background only |
| `clear`, `blind`, `skip`, `cashout`, `next`, `reroll` | No extra fields |
| `sort` | `by` set to `rank` or `suit` |
| `buy`, `pack`, `voucher` | One-based `index` in the corresponding shop area |
| `click`, `right`, `hover`, `drag` | Normalized 1920×1080 coordinates `x`, `y`. Drag also needs `to_x`, `to_y` |

### Handle each response

- `preview` sends no input. `input_sent` only indicates dispatch. Always check the returned state, even after `live_changed` or `checkpoint_changed`.
- For `STALE_REVISION` or `LIVE_STATE_UNAVAILABLE`, read the state again. Plan the action again. A game update can change the LuaJIT layout. WGS data may lag and cannot confirm current selections.
- For `INPUT_UNCERTAIN`, `UNCONFIRMED` or a lost reply, inspect the game before retrying. **`request_id` correlates replies. It does not prevent duplicate actions.** Use one writer per game.
- Exit codes are 0 for success, 1 for errors and 2 for unconfirmed operations. A stream returns its highest exit code. Inspect each line.
- Keep `full` output private. The decoded save can include the seed and undealt cards.

Created by ap2332 and Codex with AI-generated content. No game assets are included. Choose [MIT-0](LICENSE-mit-0.md), [0BSD](LICENSE-0bsd.md) or [CC0](LICENSE-cc0.md).
