$lines = Get-Content 'Assets/Scenes/Home.unity'
$childIds = @('1542401794', '1137377430', '560210759', '991523681', '1039502286', '747326801', '2135586434', '1890368466')
foreach ($id in $childIds) {
    for ($i = 0; $i -lt $lines.Count; $i++) {
        if ($lines[$i] -match "component: \{fileID: $id\}") {
            # look back for m_Name
            for ($j = [Math]::Max(0, $i - 10); $j -lt [Math]::Min($lines.Count, $i + 15); $j++) {
                if ($lines[$j] -match "m_Name: (.*)") {
                    Write-Host "$id -> $($matches[1])"
                    break
                }
            }
            break
        }
    }
}
