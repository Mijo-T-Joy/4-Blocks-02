$content = Get-Content -Path "Assets/Scenes/Home.unity" -Raw

function Get-Block($id) {
    $pattern = "(?ms)^--- !u!\d+ &$id\b.*?(?=^--- !u!|\Z)"
    if ($content -match $pattern) {
        return $Matches[0]
    }
    return $null
}

Write-Output "=== ResetButton GO 560210758 ==="
Write-Output (Get-Block "560210758")
Write-Output (Get-Block "560210759")
Write-Output (Get-Block "560210761")

Write-Output "=== FreePlayButton GO 1890368463 ==="
Write-Output (Get-Block "1890368463")
Write-Output (Get-Block "1890368466")
Write-Output (Get-Block "1890368464")
