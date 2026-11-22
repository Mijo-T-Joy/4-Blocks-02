$content = Get-Content -Path "Assets/Scenes/Home.unity" -Raw
$matches = [regex]::Matches($content, '--- !u!\d+ &(\d+)')
$ids = @()
foreach ($m in $matches) {
    $ids += [long]$m.Groups[1].Value
}
Write-Output "Total IDs: $($ids.Count)"
$sorted = $ids | Sort-Object
Write-Output "Min ID: $($sorted[0])"
Write-Output "Max ID: $($sorted[-1])"

# Check if specific candidate IDs exist
$candidates = @(1750000001, 1750000002, 1750000003, 1750000004, 1750000005, 1750000006)
foreach ($c in $candidates) {
    if ($ids -contains $c) {
        Write-Output "Conflict on $c"
    } else {
        Write-Output "Free ID: $c"
    }
}
