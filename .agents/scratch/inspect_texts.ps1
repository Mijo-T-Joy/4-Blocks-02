$content = Get-Content -Path "Assets/Scenes/Home.unity" -Raw

function Get-Block($id) {
    $pattern = "(?ms)^--- !u!\d+ &$id\b.*?(?=^--- !u!|\Z)"
    if ($content -match $pattern) {
        return $Matches[0]
    }
    return $null
}

$interestingIds = @('650395538', '1636981149', '1636981151', '1732327909', '166815696', '1320825239', '407580384', '1137377431', '1137377432')
foreach ($id in $interestingIds) {
    $b = Get-Block $id
    if ($b) {
        Write-Output "=== Block $id ==="
        $lines = $b -split "`r?`n"
        Write-Output ($lines[0..[Math]::Min(20, $lines.Length-1)] -join "`r`n")
        if ($b -match "m_text: ([^\r\n]+)") {
            Write-Output "   m_text: $($Matches[1])"
        }
    }
}
