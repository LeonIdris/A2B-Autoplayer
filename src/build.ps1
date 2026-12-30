param([switch]$Smoke,[Parameter(Mandatory=$true)][string]$Game,[string]$Core,[string]$Out="Autoplayer.dll")
if(!$Core){$Core=Join-Path $Game "BepInEx\core"}
$m=Join-Path $Game A2B_Data\Managed
$refs=@('Facepunch.Steamworks.Win64','Assembly-CSharp','UnityEngine','UnityEngine.CoreModule','UnityEngine.IMGUIModule','UnityEngine.TextRenderingModule','UnityEngine.InputLegacyModule','UnityEngine.UI','Unity.TextMeshPro','netstandard','mscorlib','System','System.Core') | ForEach-Object {"/r:$m\$_.dll"}
if($Smoke){$refs+='/define:SMOKE'}
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize /nostdlib /noconfig /target:library "/out:$Out" "/r:$Core\BepInEx.dll" @refs "$PSScriptRoot\Player.cs" "$PSScriptRoot\DicePlanner.cs" "$PSScriptRoot\Campaign.cs" "$PSScriptRoot\Optimize.cs" "$PSScriptRoot\Engine.cs" "$PSScriptRoot\Synthesis.cs"
if($LASTEXITCODE){throw 'build failed'}




