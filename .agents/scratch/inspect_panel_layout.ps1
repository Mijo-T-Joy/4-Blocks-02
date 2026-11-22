$content = Get-Content -Path "Assets/Scenes/Home.unity" -Raw

function Get-Block($id) {
    $pattern = "(?ms)^--- !u!\d+ &$id\b.*?(?=^--- !u!|\Z)"
    if ($content -match $pattern) {
        return $Matches[0]
    }
    return $null
}

# Inspect 928282134 (where OptionsController is)
$go = Get-Block "928282134"
Write-Output "=== OptionsController Host GameObject ==="
Write-Output $go

# Inspect children of OptionsPanel
$childIds = @('1542401794', '1137377430', '560210759', '991523681', '1039502286', '747326801', '2135586434', '1890368466')
foreach ($cid in $childIds) {
    $rt = Get-Block $cid
    if ($rt -and $rt -match "m_GameObject: \{fileID: (\d+)\}") {
        $goid = $Matches[1]
        $goblock = Get-Block $goid
        $name = "Unknown"
        if ($goblock -and $goblock -match "m_Name: ([^\r\n]+)") {
            $name = $Matches[1]
        }
        $pos = ""
        if ($rt -match "m_AnchoredPosition: \{x: ([^,]+), y: ([^}]+)\}") {
            $pos = "Pos: ($($Matches[1]), $($Matches[2]))"
        }
        $size = ""
        if ($rt -match "m_SizeDelta: \{x: ([^,]+), y: ([^}]+)\}") {
            $size = "Size: ($($Matches[1]), $($Matches[2]))"
        }
        Write-Output "Child RT $cid -> GO $($goid) '$name' $pos $size"
    }
}
