param([Parameter(Mandatory=$true)][string]$Game)
$ErrorActionPreference='Stop'
$csc="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$tasks=Join-Path $Game 'A2B_Data\task'
if(!(Test-Path $tasks)){throw "Missing $tasks"}
$dst=Join-Path $PSScriptRoot 'test-results'
New-Item -ItemType Directory -Path $dst -Force | Out-Null
$common=@("$PSScriptRoot\Optimize.cs","$PSScriptRoot\Engine.cs","$PSScriptRoot\Synthesis.cs")
foreach($name in 'Benchmark','Generalization','Variants'){
 $exe=Join-Path $dst "$name.exe"
 $src=@("$PSScriptRoot\$name.cs")
 if($name -eq 'Variants'){$src+="$PSScriptRoot\Generalization.cs"}
 $main=if($name -eq 'Benchmark'){'T'}elseif($name -eq 'Variants'){'Variants'}else{'A2BAI.Generalization'}
 & $csc /nologo /optimize /warn:0 /r:System.Web.Extensions.dll "/main:$main" "/out:$exe" @common @src
 if($LASTEXITCODE){throw "Build $name"}
 $runs=if($name -eq 'Generalization'){@(0,20)}else{0}
 foreach($n in $runs){
  $report=Join-Path $dst "$name-$n.txt"
  & $exe $tasks $n | Set-Content $report
  $rows=Get-Content $report
  $passes=($rows | Select-String -Pattern ' PASS ').Count
  Write-Output "$name $n%  $passes / $($rows.Count)"
  if($LASTEXITCODE -or !$passes -or $passes -ne $rows.Count){throw "Check $report"}
 }
}

