$c = [System.IO.File]::ReadAllText('Assets/Scripts/Core/CameraScaler.cs')
$o = ($c.ToCharArray() | Where-Object { $_ -eq '{' }).Count
$cl = ($c.ToCharArray() | Where-Object { $_ -eq '}' }).Count
Write-Host "Open: $o, Close: $cl"
