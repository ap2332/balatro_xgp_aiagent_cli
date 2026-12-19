# Balatro CLI agent guide

Use `bal schema` for the operation catalog, then keep one `bal --background json` process open. Each input and output is one JSON object per line. End stdin when finished. Gamepad input requires the Store game and ViGEmBus. See README for setup.

## Read before acting

    {"op":"live","request_id":"observe","fields":["phase","paused","won","ante","round","score","target","money","hand","selected","hands_left","discards_left","focus_area","focus_index","focus_button","shortcuts"]}

Field selection keeps revision, source and live. Unknown or unavailable fields are omitted. Treat missing data as unknown. WGS checkpoints can lag and contain private data. Never substitute a checkpoint revision for a live one.

## Preview and execute

Use the latest revision from the same source. Positions start at 1. Preview does not press buttons. Replace the placeholder and inspect the preview before adding execute=true to a user-authorized action.

    {"op":"select","revision":"<revision>","cards":[1,3],"fields":["hand","selected"]}
    {"op":"select","revision":"<revision>","cards":[1,3],"execute":true,"fields":["selected","phase"]}

Check the actual selection, phase and score after each command. Selection is reversible. Play, discard and purchases affect the run. Direct CLI actions execute immediately. Raw gamepad buttons can affect other apps. Only one agent should act at a time.

## Recovery

- STALE_REVISION or TRANSITION means read again and replan.
- INPUT_UNCERTAIN, a lost response or UNCONFIRMED means stop submitting actions until live state has been checked. Do not replay blindly.
- INVALID_JSON or INVALID_ARGUMENT means fix the request. GAME_UNAVAILABLE means check the game. For REQUEST_FAILED inspect the error and state.
- request_id is echoed for correlation only. No persistent operation log or deduplication is provided. Exit 0 means success, 1 means error, 2 means unconfirmed. A stream returns the highest code. Inspect every response.
- pad-status reports the remaining idle time in milliseconds without extending it. pad-connect refreshes the five-minute timeout. pad-disconnect releases the shared virtual controller immediately.

## Check the installation

Run `Test-Agent.ps1` in PowerShell to check discovery, input type validation, request correlation, stream recovery and offline self-tests. It sends no game input.

For LIVE_STATE_UNAVAILABLE, issue a fresh live read after a short delay. If repeated, check that the game is ready and the build is supported. A failed action must be reconciled against current state before considering more input. Only read-only requests can be marked retryable.

## Goal commands

Use [goal commands](README.md#goal-commands-in-060) instead of raw buttons. Inspect `profile` before any run change. Use `catalog` once per session. On a normal win, background play includes the payout. If the state is already `shop`, do not send another cashout. Examples are previews.

    {"op":"new-run","profile":3,"deck":"b_red","stake":1,"seed":"TEST1234","revision":"<revision>"}
    {"op":"challenge","profile":3,"index":1,"revision":"<revision>"}
    {"op":"use","index":1,"cards":[1,2],"revision":"<revision>","fields":["hand","consumables"]}
    {"op":"play","cards":[1,2],"auto_cashout":true,"revision":"<revision>","fields":["phase","money","shop","hand"]}

## Blind selection in 0.6.1

Run `bal.exe --background focus-blind` to restore controller focus without accepting the blind. `bal.exe --background blind` does this automatically and confirms once. Both support JSONL with a live revision and execute flag. The CLI stops after four unchanged directional inputs or eight moves total. It retries transient snapshot transitions twice. A failed search or unconfirmed selection triggers a 30 second cooldown on matching revisions.

Stop on `FOCUS_EXHAUSTED`, `FOCUS_COOLDOWN` or unconfirmed input. Read live state before deciding what to do next. `SANDBOX_RESTRICTED` means visibility is limited. Check permissions in the game desktop session. A null running value means unknown.
