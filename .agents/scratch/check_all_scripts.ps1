$scripts = Get-ChildItem -Path "Assets/Scripts" -Recurse -Filter *.cs
$errorCount = 0
foreach ($s in $scripts) {
    $text = Get-Content $s.FullName -Raw
    $openBraces = ([regex]::Matches($text, '\{')).Count
    $closeBraces = ([regex]::Matches($text, '\}')).Count
    if ($openBraces -ne $closeBraces) {
        Write-Error "Brace mismatch in $($s.FullName): $openBraces { vs $closeBraces }"
        $errorCount++
    }
}
if ($errorCount -eq 0) {
    Write-Output "All $($scripts.Count) C# scripts verified: Braces perfectly balanced!"
} else {
    Write-Error "$errorCount scripts with brace mismatches!"
}
