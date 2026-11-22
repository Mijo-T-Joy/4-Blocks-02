$content = Get-Content -Path "Assets/Scenes/GamePlay.unity" -Raw
$matches = [regex]::Matches($content, '--- !u!114 &\d+[\s\S]*?m_Script: \{fileID: 11500000, guid: [^}]+\}[\s\S]*?(?=--- !u!|$)')
foreach ($m in $matches) {
    if ($m.Value -match "GameManager") {
        Write-Output "FOUND GameManager component in GamePlay.unity:"
        Write-Output $m.Value
    }
}
