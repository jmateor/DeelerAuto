$src = "C:/Users/josem/OneDrive/Escritorio/proyecto/Facturapro/Docs/RNC_Contribuyentes_Actualizado_09_May_2026.csv"
$dst = "C:/Users/josem/OneDrive/Escritorio/proyecto/Facturapro/Docs/RNC_Contribuyentes_utf8.csv"
$iso = [System.Text.Encoding]::GetEncoding("iso-8859-1")
$bytes = [System.IO.File]::ReadAllBytes($src)
$text = $iso.GetString($bytes)
$text = $text -replace '"',''
[System.IO.File]::WriteAllText($dst, $text, [System.Text.Encoding]::UTF8)
Write-Host "Conversion done. Rows: $($text.Split("`n").Length)"
