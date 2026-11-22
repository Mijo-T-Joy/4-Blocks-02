$content = Get-Content -Path "Assets/Scenes/GamePlay.unity" -Raw
if ($content -match '(?ms)--- !u!114 &1756176301\b.*?(?=^--- !u!|\Z)') {
    Write-Output $Matches[0]
}
