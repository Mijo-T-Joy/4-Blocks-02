$guids = @('1dbaad69cbe7fa04199636488c2d68bc', 'd22f8acbaa109064f9367669c5824b53')
Get-ChildItem -Path Assets -Recurse -Filter *.meta | ForEach-Object {
    $line = Get-Content $_.FullName | Select-String "guid: " | Select-Object -First 1
    if ($line) {
        foreach ($g in $guids) {
            if ($line -match $g) {
                Write-Output "$($_.FullName) matches $g"
            }
        }
    }
}
