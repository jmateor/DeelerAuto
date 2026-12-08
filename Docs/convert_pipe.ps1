Add-Type -AssemblyName Microsoft.VisualBasic
$src = "C:/Users/josem/OneDrive/Escritorio/proyecto/Facturapro/Docs/RNC_Contribuyentes_Actualizado_09_May_2026.csv"
$dst = "C:/Users/josem/OneDrive/Escritorio/proyecto/Facturapro/Docs/RNC_Contribuyentes_pipe.csv"

$reader = New-Object Microsoft.VisualBasic.FileIO.TextFieldParser($src)
$reader.TextFieldType = "Delimited"
$reader.SetDelimiters(",")
$reader.HasFieldsEnclosedInQuotes = $true
$reader.TrimWhiteSpace = $false

$writer = [System.IO.StreamWriter]::new($dst, $false, [System.Text.Encoding]::UTF8)
$count = 0
while (-not $reader.EndOfData) {
    $fields = $reader.ReadFields()
    if ($fields.Length -ge 6) {
        $line = ($fields[0..5] -join "|")
        $writer.WriteLine($line)
        $count++
    }
}
$reader.Close()
$writer.Close()
Write-Host "Done. Rows written: $count"
