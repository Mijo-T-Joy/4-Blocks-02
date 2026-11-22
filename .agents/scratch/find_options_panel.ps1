$content = Get-Content -Path "Assets/Scenes/Home.unity" -Raw
$idx = $content.IndexOf("m_Name: OptionsPanel")
if ($idx -ge 0) {
    $start = [Math]::Max(0, $idx - 200)
    $length = [Math]::Min(2500, $content.Length - $start)
    Write-Output $content.Substring($start, $length)
} else {
    Write-Output "OptionsPanel not found"
}
