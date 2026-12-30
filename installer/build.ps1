param([Parameter(Mandatory=$true)][string]$Zip,[string]$Out="A2B-Autoplayer-Setup.exe")
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /platform:x64 /optimize /r:System.IO.Compression.dll "/resource:$Zip,payload" "/out:$Out" "$PSScriptRoot\Setup.cs"
if($LASTEXITCODE){throw "Build failed"}
