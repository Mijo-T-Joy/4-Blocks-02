$content = Get-Content -Path "Assets/Scenes/Home.unity" -Raw

function Get-Block($id) {
    $pattern = "(?ms)^--- !u!\d+ &$id\b.*?(?=^--- !u!|\Z)"
    if ($content -match $pattern) {
        return $Matches[0]
    }
    return $null
}

Write-Output "=== MusicSlider Component 1039502287 ==="
Write-Output (Get-Block "1039502287")

Write-Output "=== SFXSlider Component 747326800 ==="
Write-Output (Get-Block "747326800")
