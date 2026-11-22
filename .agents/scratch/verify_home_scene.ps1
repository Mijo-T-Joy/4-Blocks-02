$content = Get-Content -Path "Assets/Scenes/Home.unity" -Raw

function Get-Block($id) {
    $pattern = "(?ms)^--- !u!\d+ &$id\b.*?(?=^--- !u!|\Z)"
    if ($content -match $pattern) {
        return $Matches[0]
    }
    return $null
}

Write-Output "=== OptionsController 928282135 ==="
Write-Output (Get-Block "928282135")

Write-Output "=== OptionsPanel RectTransform 155457843 ==="
Write-Output (Get-Block "155457843")

Write-Output "=== MuteButton 1750000001 ==="
Write-Output (Get-Block "1750000001")

Write-Output "=== MuteButton RectTransform 1750000002 ==="
Write-Output (Get-Block "1750000002")

Write-Output "=== MuteButton Text 1750000009 ==="
$mbText = Get-Block "1750000009"
if ($mbText -match "m_text: ([^\r\n]+)") {
    Write-Output "MuteButton Text: $($Matches[1])"
}

Write-Output "=== ResetButton Text 650395539 ==="
$rbText = Get-Block "650395539"
if ($rbText -match "m_text: ([^\r\n]+)") {
    Write-Output "ResetButton Text: $($Matches[1])"
}

Write-Output "=== ResetButton Button 560210760 ==="
$rbBtn = Get-Block "560210760"
if ($rbBtn -match "m_MethodName: ([^\r\n]+)") {
    Write-Output "ResetButton MethodName: $($Matches[1])"
}
