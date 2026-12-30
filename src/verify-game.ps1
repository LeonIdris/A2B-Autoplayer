param([string]$Save,[string]$Log,[string]$Tasks,[string]$Report)
$ErrorActionPreference='Stop'
$progress=(Get-Content -LiteralPath (Join-Path $Save 'globalSaveFile.sav') -Raw | ConvertFrom-Json).data
$wins=@(Select-String -LiteralPath $Log -Pattern '\] WIN (c\d+_\d+_\w+)$' | ForEach-Object {$_.Matches[0].Groups[1].Value})
$submissions=@(Select-String -LiteralPath $Log -Pattern '游戏判题 (c\d+_\d+_\w+) ' | ForEach-Object {$_.Matches[0].Groups[1].Value})
$levels=Get-ChildItem -LiteralPath $Tasks -Filter 'c*.a2b' | Sort-Object @{Expression={[int]$_.BaseName.Split('_')[0].Substring(1)}},@{Expression={[int]$_.BaseName.Split('_')[1]}}
$results=foreach($f in $levels){
 $id=$f.BaseName
 $t=Get-Content -LiteralPath $f.FullName -Raw | ConvertFrom-Json
 $entry=$progress | Where-Object id -eq $id
 if(!$entry.solved){continue}
 $path=Join-Path $Save ($id+$entry.lastpanel+'.sav')
 $actual=(Get-Content -LiteralPath $path -Raw).Trim().Replace("`r","")
 $match=Select-String -LiteralPath $Log -SimpleMatch "游戏判题 $id "
 $generated=($match.Line -split "游戏判题 $id ")[1].Replace(" | ","`n").Trim()
 $lines=$actual.Split("`n").Count
 if(!$entry.challenge -or $lines -gt $t.min_lines){throw "Challenge missed $id"}
 if($actual -cne $generated -or $entry.challenge_line -ne $lines){throw "Mismatch $id"}
 [pscustomobject]@{Level=$id;Cases=$t.input.Count;Lines=$lines;Target=$t.min_lines;Challenge=$entry.challenge;SavedWin=$entry.solved;LoggedWin=($wins -contains $id);CodeMatches=$true}
}
$results | Export-Csv -LiteralPath $Report -Encoding utf8
"Verified $($results.Count) wins, challenges $(($results|Where-Object Challenge).Count), levels $($levels.Count)"
if($results.Count -ne $levels.Count -or ($submissions -join ',') -cne ($levels.BaseName -join ',')){throw 'Incomplete or out of order'}


