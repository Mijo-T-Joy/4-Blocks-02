$content = Get-Content -Path "Assets/Scenes/Home.unity" -Raw
for ($i = 1750000001; $i -le 1750000020; $i++) {
    if ($content -match "&$i\b") {
        Write-Output "ID $i in use"
    }
}
Write-Output "Done checking."
