# Read-only JSONL smoke test. No game, controller or checkpoint is required.
$ErrorActionPreference='Stop'
$exe=Join-Path $PSScriptRoot 'bal.exe'
$schema=& $exe schema | ConvertFrom-Json
if($LASTEXITCODE -ne 0 -or $schema.protocol -ne 'JSON Lines' -or $schema.actions -notcontains 'play'){throw 'Invalid operation catalog'}
foreach($op in "use","new-run","challenge","profile","new-menu","main-menu","continue","blind","cashout","next","reroll"){
    if($schema.background_actions -notcontains $op){throw "Missing background action $op"}
}
if($schema.queries -notcontains "catalog" -or ($schema.actions -match "delete")){throw "Unexpected schema"}
$cases=@(
    '{"op":"schema","request_id":"first"}'
    '{"op":"unknown","request_id":"bad"}'
    '{"op":"play","execute":"true"}'
    '{"op":"state","fields":"phase"}'
    'not-json'
    '{"op":"schema","request_id":"last"}'
)
$raw=$cases | & $exe --background json
if($LASTEXITCODE -ne 1 -or $raw.Count -ne $cases.Count){throw 'Unexpected stream exit or response count'}
$rows=@($raw|ForEach-Object {$_|ConvertFrom-Json})
if($rows[0].request_id -ne 'first' -or $rows[5].request_id -ne 'last' -or !$rows[5].ok){throw 'Missing correlation or recovery'}
foreach($i in 1..4){
    $expected=if($i -eq 4){'INVALID_JSON'}else{'INVALID_ARGUMENT'}
    if($rows[$i].error_code -ne $expected -or $rows[$i].ok -or $rows[$i].input_may_have_started){throw "Unexpected error at $i"}
}
& $exe test
if($LASTEXITCODE -ne 0){throw 'Self-test failed'}
@{ok=$true;version=$schema.version;jsonl_cases=$rows.Count}|ConvertTo-Json -Compress
