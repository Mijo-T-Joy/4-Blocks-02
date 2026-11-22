$content = Get-Content -Path "Assets/Scenes/Home.unity" -Raw

# Find OptionsController component
$matches = [regex]::Matches($content, '--- !u!114 &(\d+)[\s\S]*?m_Script: \{fileID: 11500000, guid: [^}]+\}[\s\S]*?(?=--- !u!|$)')
foreach ($m in $matches) {
    if ($m.Value -match "OptionsController") {
        Write-Output "FOUND OptionsController:"
        Write-Output $m.Value
    }
}

# Also find details on the children of OptionsPanel
$ids = @('1542401794', '1137377430', '560210759', '991523681', '1039502286', '747326801', '2135586434', '1890368466')
foreach ($id in $ids) {
    Write-Output "================ ID: $id ================"
    # Find GameObject or RectTransform with this ID
    $pattern = "--- !u!\d+ &$id[\s\S]*?(?=--- !u!|\Z)"
    if ($content -match $pattern) {
        $block = $matches[0].Value
        # Let's get the GameObject name
        if ($block -match "m_GameObject: \{fileID: (\d+)\}") {
            $goId = $Matches[1]
            if ($content -match "--- !u!1 &$goId\b[\s\S]*?m_Name: ([^\r\n]+)") {
                Write-Output "GameObject: $($Matches[1]) (ID: $goId)"
            }
        }
        # Print first few lines of block
        $lines = $block -split "`r?`n"
        Write-Output ($lines[0..[Math]::Min(15, $lines.Length-1)] -join "`r`n")
    }
}
