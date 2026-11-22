$logPath = "$env:LOCALAPPDATA\Unity\Editor\Editor.log"
if (Test-Path $logPath) {
    Get-Content $logPath -Tail 30
} else {
    Write-Output "Editor.log not found at standard path."
}
