$path = "Assets/Scenes/GamePlay.unity"
$content = Get-Content -Path $path -Raw
$target = "winSceneTransitionDelay: 0.5"
$replacement = "winSceneTransitionDelay: 0.15"

if ($content.Contains($target)) {
    $content = $content.Replace($target, $replacement)
    Set-Content -Path $path -Value $content -NoNewline
    Write-Output "Successfully updated winSceneTransitionDelay to 0.15 in GamePlay.unity"
} else {
    Write-Warning "Could not find '$target' in GamePlay.unity"
}
