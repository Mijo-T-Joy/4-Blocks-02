$content = Get-Content -Path "Assets/Scenes/Home.unity" -Raw

function Get-Block($id) {
    $pattern = "(?ms)^--- !u!\d+ &$id\b.*?(?=^--- !u!|\Z)"
    if ($content -match $pattern) {
        return $Matches[0]
    }
    return $null
}

Write-Output "=== OptionsController Component 928282135 ==="
Write-Output (Get-Block "928282135")

Write-Output "=== ResetButton Text Component 650395539 ==="
Write-Output (Get-Block "650395539")

Write-Output "=== FreePlay Text Component 1636981151 ==="
Write-Output (Get-Block "1636981151")
