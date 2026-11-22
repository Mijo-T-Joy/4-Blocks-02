$content = Get-Content -Path "Assets/Scenes/Home.unity" -Raw
$pattern = "(?ms)^--- !u!114 &\d+.*?CanvasScaler.*?(?=^--- !u!|\Z)"
if ($content -match $pattern) {
    Write-Output $Matches[0]
}
