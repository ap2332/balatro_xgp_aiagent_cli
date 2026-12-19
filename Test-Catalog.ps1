# Read-only smoke test against a running Store game. Sends no input.
$ErrorActionPreference='Stop'
$exe=Join-Path $PSScriptRoot 'bal.exe'
$catalog=& $exe catalog | ConvertFrom-Json
if($LASTEXITCODE){throw 'Catalog unavailable'}
$expected=@{Joker=150;Tarot=22;Planet=12;Spectral=18;Back=16;Edition=5;Enhanced=8;Booster=32;Voucher=32}
$cards=$catalog.P_CENTERS.PSObject.Properties.Value
foreach($key in $expected.Keys){
    if(@($cards|Where-Object set -eq $key).Count -lt $expected[$key]){throw "Incomplete $key"}
}
foreach($item in @{P_TAGS=24;P_BLINDS=30;P_SEALS=4;P_CARDS=52}.GetEnumerator()){
    if(@($catalog.($item.Key).PSObject.Properties).Count -lt $item.Value){throw "Incomplete $($item.Key)"}
}
if($catalog.challenges.Count -lt 20){throw 'Incomplete challenges'}
$s=& $exe live|ConvertFrom-Json
if($LASTEXITCODE -or !$s.live -or !$s.profile){throw 'Live state unavailable'}
foreach($area in 'hand','jokers','consumables','shop','shop_booster','shop_vouchers','pack_cards'){
    foreach($card in $s.$area){
        foreach($key in 'id','edition','seal','enhancement','ability'){
            if($card.PSObject.Properties.Name -notcontains $key){throw "Missing $area.$key"}
        }
    }
}
@{ok=$true;centers=$cards.Count;challenges=$catalog.challenges.Count}|ConvertTo-Json -Compress
