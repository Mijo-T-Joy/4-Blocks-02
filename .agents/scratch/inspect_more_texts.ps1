$content = Get-Content -Path "Assets/Scenes/Home.unity" -Raw

function Get-Block($id) {
    $pattern = "(?ms)^--- !u!\d+ &$id\b.*?(?=^--- !u!|\Z)"
    if ($content -match $pattern) {
        return $Matches[0]
    }
    return $null
}

$interestingIds = @('650395537', '1732327908')
foreach ($id in $interestingIds) {
    $b = Get-Block $id
    if ($b) {
        Write-Output "=== Block $id ==="
        Write-Output $b
    }
}
# Also find components on 650395537
if ($content -match "--- !u!114 &\d+[\s\S]*?m_GameObject: \{fileID: 650395537\}[\s\S]*?(?=--- !u!|\Z)") {
    Write-Output "=== Component on 650395537 ==="
    Write-Output $Matches[0]
}
if ($content -match "--- !u!114 &\d+[\s\S]*?m_GameObject: \{fileID: 1732327908\}[\s\S]*?(?=--- !u!|\Z)") {
    Write-Output "=== Component on 1732327908 ==="
    Write-Output $Matches[0]
}
