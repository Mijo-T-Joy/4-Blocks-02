$content = Get-Content -Path "Assets/Scenes/LevelComplete.unity" -Raw
$matches = [regex]::Matches($content, '--- !u!114 &\d+[\s\S]*?m_Script: \{fileID: 11500000, guid: [^}]+\}[\s\S]*?(?=--- !u!|$)')
foreach ($m in $matches) {
    if ($m.Value -match "LevelCompleteController") {
        Write-Output "FOUND LevelCompleteController in LevelComplete.unity:"
        Write-Output $m.Value
    }
}
