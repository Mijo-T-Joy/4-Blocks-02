$content = Get-Content -Path "Assets/Scenes/Home.unity" -Raw

function Get-Block($id) {
    $pattern = "(?ms)^--- !u!\d+ &$id\b.*?(?=^--- !u!|\Z)"
    if ($content -match $pattern) {
        return $Matches[0]
    }
    return $null
}

$childIds = @('1542401794', '1137377430', '560210759', '991523681', '1039502286', '747326801', '2135586434', '1890368466')
foreach ($cid in $childIds) {
    $rt = Get-Block $cid
    if ($rt -and $rt -match "m_GameObject: \{fileID: (\d+)\}") {
        $goid = $Matches[1]
        $goblock = Get-Block $goid
        Write-Output "=========================================="
        Write-Output "GO $goid"
        Write-Output $goblock
        Write-Output "RT $cid"
        Write-Output $rt
    }
}
