# Convertit <dossier>\bande_*.wav en MP3 avec l'encodeur de Windows
param([string]$Dossier)
Add-Type -AssemblyName System.Runtime.WindowsRuntime
$null = [Windows.Media.Transcoding.MediaTranscoder,Windows.Media.Transcoding,ContentType=WindowsRuntime]
$null = [Windows.Storage.StorageFile,Windows.Storage,ContentType=WindowsRuntime]
$null = [Windows.Media.MediaProperties.MediaEncodingProfile,Windows.Media.MediaProperties,ContentType=WindowsRuntime]
$m = [System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 }
$op = @($m | Where-Object { $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' })[0]
$ac = @($m | Where-Object { $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncActionWithProgress`1' })[0]
function Wait-Op($o, $t) { $k = $op.MakeGenericMethod($t).Invoke($null, @($o)); $k.Wait(); $k.Result }
$dir = (Resolve-Path $Dossier).Path
$folder = Wait-Op ([Windows.Storage.StorageFolder]::GetFolderFromPathAsync($dir)) ([Windows.Storage.StorageFolder])
foreach ($w in Get-ChildItem "$dir\bande_*.wav") {
  $in = Wait-Op ([Windows.Storage.StorageFile]::GetFileFromPathAsync($w.FullName)) ([Windows.Storage.StorageFile])
  $out = Wait-Op ($folder.CreateFileAsync("$($w.BaseName).mp3", [Windows.Storage.CreationCollisionOption]::ReplaceExisting)) ([Windows.Storage.StorageFile])
  $prof = [Windows.Media.MediaProperties.MediaEncodingProfile]::CreateMp3([Windows.Media.MediaProperties.AudioEncodingQuality]::High)
  $prof.Audio.ChannelCount = 1; $prof.Audio.Bitrate = 128000
  $p = Wait-Op ((New-Object Windows.Media.Transcoding.MediaTranscoder).PrepareFileTranscodeAsync($in, $out, $prof)) ([Windows.Media.Transcoding.PrepareTranscodeResult])
  if (-not $p.CanTranscode) { throw "$($w.Name) : $($p.FailureReason)" }
  $ac.MakeGenericMethod([double]).Invoke($null, @($p.TranscodeAsync())).Wait()
}
