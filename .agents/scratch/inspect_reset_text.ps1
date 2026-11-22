$content = Get-Content -Path "Assets/Scenes/Home.unity" -Raw
$pattern = "(?ms)^--- !u!114 &\d+.*?m_GameObject: \{fileID: 650395537\}.*?(?=^--- !u!|\Z)"
if ($content -match $pattern) {
    Write-Output $Matches[0]
}
