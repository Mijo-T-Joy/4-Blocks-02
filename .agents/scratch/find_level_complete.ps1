Get-ChildItem -Path Assets/Scripts -Recurse -Filter *.cs | Select-String -Pattern "LevelComplete|win|IsComplete|LoadScene" | ForEach-Object {
    "$($_.Path):$($_.LineNumber): $($_.Line.Trim())"
}
