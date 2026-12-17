$ErrorActionPreference = 'Stop'

$root = 'C:\Users\froggy\OneDrive\Desktop\gaz'
$bodyPath = 'C:\Users\froggy\AppData\Local\Temp\opencode\body3.docx'
$outDocx = 'C:\Users\froggy\AppData\Local\Temp\opencode\course-final.docx'
$outPdf = 'C:\Users\froggy\AppData\Local\Temp\opencode\course-final.pdf'
$targetDocx = Join-Path $root 'Курсовая_Газпромнефть_ИТО.docx'
$targetPdf = Join-Path $root 'docs\Курсовая_Газпромнефть_ИТО.pdf'

$word = New-Object -ComObject Word.Application
$word.Visible = $false
$word.DisplayAlerts = 0
$doc = $word.Documents.Open($bodyPath)
$sel = $word.Selection

function Wrap-Code {
    param([string]$text, [int]$limit = 84)
    $out = New-Object System.Collections.Generic.List[string]
    foreach ($line in ($text -split "`r?`n")) {
        $l = $line
        $lead = 0
        while ($lead -lt $l.Length -and $l[$lead] -eq ' ') { $lead++ }
        $pad = ' ' * ([Math]::Min($lead + 4, 28))
        while ($l.Length -gt $limit) {
            $cut = $l.LastIndexOf(' ', [Math]::Min($limit, $l.Length - 1))
            if ($cut -lt 20) { $cut = $limit }
            $out.Add($l.Substring(0, $cut).TrimEnd())
            $l = $pad + $l.Substring($cut).TrimStart()
        }
        $out.Add($l)
    }
    return ($out -join "`n")
}

function Add-Title($letter, $title) {
    $sel.EndKey(6) | Out-Null
    $sel.Style = $doc.Styles.Item(-2)
    $sel.TypeText("ПРИЛОЖЕНИЕ $letter")
    $sel.TypeParagraph()

    $sel.Style = $doc.Styles.Item(-1)
    $pf = $sel.ParagraphFormat
    $pf.Alignment = 1
    $pf.FirstLineIndent = 0
    $pf.SpaceBefore = 0
    $pf.SpaceAfter = 12
    $pf.LineSpacingRule = 0
    $sel.Font.Name = 'Times New Roman'
    $sel.Font.Size = 14
    $sel.Font.Bold = $false
    $sel.TypeText($title)
    $sel.TypeParagraph()
}

function Add-Code($text, [double]$fontSize = 9, [int]$limit = 84) {
    $clean = Wrap-Code -text $text -limit $limit
    $tmp = Join-Path $env:TEMP ('listing_' + [guid]::NewGuid().ToString('N') + '.txt')
    [System.IO.File]::WriteAllText($tmp, $clean, (New-Object System.Text.UTF8Encoding($true)))

    $sel.EndKey(6) | Out-Null
    $pf = $sel.ParagraphFormat
    $pf.Alignment = 0
    $pf.FirstLineIndent = 0
    $pf.SpaceBefore = 0
    $pf.SpaceAfter = 0
    $pf.LineSpacingRule = 0
    $sel.TypeParagraph()

    $table = $doc.Tables.Add($sel.Range, 1, 1)
    $table.Borders.InsideLineStyle = 1
    $table.Borders.OutsideLineStyle = 1
    $table.AllowAutoFit = $false
    $table.Rows.Item(1).AllowBreakAcrossPages = $true
    $table.TopPadding = 0
    $table.BottomPadding = 0
    $table.LeftPadding = 2
    $table.RightPadding = 2
    $table.Columns.Item(1).Width = $word.CentimetersToPoints(16.4)

    $cell = $table.Cell(1, 1)
    $cell.Range.InsertFile($tmp)
    $rng = $cell.Range
    $rng.Font.Name = 'Courier New'
    $rng.Font.Size = $fontSize
    $rng.Font.Color = 0
    $cpf = $rng.ParagraphFormat
    $cpf.LineSpacingRule = 0
    $cpf.SpaceBefore = 0
    $cpf.SpaceAfter = 0
    $cpf.FirstLineIndent = 0
    $cpf.Alignment = 0

    # InsertFile оставляет в ячейке пустой абзац: при разрыве таблицы он
    # превращается в пустую рамку на следующей странице. Сжимаем его.
    $paras = $cell.Range.Paragraphs
    $last = $paras.Item($paras.Count)
    if ($last.Range.Text -match '^[\s\a\r\n]*$') {
        $last.Range.Font.Size = 1
        $lpf = $last.Range.ParagraphFormat
        $lpf.LineSpacingRule = 4
        $lpf.LineSpacing = 1
        $lpf.SpaceBefore = 0
        $lpf.SpaceAfter = 0
    }

    $cell.Shading.BackgroundPatternColor = 16448250
    Remove-Item $tmp -Force
    $sel.EndKey(6) | Out-Null
    Write-Output '  code ok'
}

$codeDir = Join-Path $root 'GazpromNeftITO'
$authCode = [System.IO.File]::ReadAllText((Join-Path $codeDir 'Data\AuthService.cs'), [System.Text.Encoding]::UTF8)
$rightsCode = [System.IO.File]::ReadAllText((Join-Path $codeDir 'Logic\AuthorizationService.cs'), [System.Text.Encoding]::UTF8)

Add-Title 'А' 'Листинг классов авторизации и проверки прав'
Write-Output 'title A'
Add-Code ("// Data/AuthService.cs`n" + $authCode.TrimEnd())
Add-Code ("// Logic/AuthorizationService.cs`n" + $rightsCode.TrimEnd())
Write-Output 'appendix A done'

$equipmentLines = [System.IO.File]::ReadAllLines((Join-Path $codeDir 'Data\EquipmentService.cs'), [System.Text.Encoding]::UTF8)
$partOne = $equipmentLines[0..59]
$partTwo = $equipmentLines[187..238]
$fragment = ($partOne -join "`n") + "`n`n            ...`n`n" + ($partTwo -join "`n")
Add-Title 'Б' 'Листинг фрагмента сервиса оборудования'
Add-Code ("// Data/EquipmentService.cs (фрагмент)`n" + $fragment)
Write-Output 'appendix B done'

$sqlText = [System.IO.File]::ReadAllText((Join-Path $root 'sql\database.sql'), [System.Text.Encoding]::UTF8)
$sqlParts = @()
foreach ($t in @('Employees', 'Equipment', 'Repair_History', 'Movement_Log')) {
    $m = [regex]::Match($sqlText, 'CREATE TABLE `' + $t + '`[\s\S]*?;')
    if ($m.Success) { $sqlParts += $m.Value }
}
Add-Title 'В' 'SQL-скрипт создания основных таблиц'
Add-Code ("-- Фрагмент скрипта sql/database.sql`n" + ($sqlParts -join "`n`n")) -fontSize 8 -limit 94
Write-Output 'appendix C done'

$footer = $doc.Sections.Item(1).Footers.Item(1)
$footer.Range.ParagraphFormat.Alignment = 1
$footer.Range.ParagraphFormat.FirstLineIndent = 0
$footer.Range.ParagraphFormat.SpaceBefore = 0
$footer.Range.ParagraphFormat.SpaceAfter = 0
$footer.Range.Font.Name = 'Times New Roman'
$footer.Range.Font.Size = 12
$footer.Range.Fields.Add($footer.Range, 33) | Out-Null
Write-Output 'footer ok'

$doc.Fields.Update() | Out-Null
$doc.TablesOfContents.Item(1).Update()
Write-Output 'fields ok'
$doc.Repaginate()
$pages = $doc.ComputeStatistics(2)
Write-Output "pages=$pages"

if (Test-Path $outDocx) { Remove-Item $outDocx -Force }
$doc.SaveAs2($outDocx, 16)
if (Test-Path $outPdf) { Remove-Item $outPdf -Force }
$doc.ExportAsFixedFormat($outPdf, 17)
Write-Output 'saved to temp'

$doc.Close(0)
$word.Quit()
[GC]::Collect()

if (Test-Path $targetDocx) { Remove-Item $targetDocx -Force }
Copy-Item $outDocx $targetDocx -Force
if (Test-Path $targetPdf) { Remove-Item $targetPdf -Force }
Copy-Item $outPdf $targetPdf -Force
Write-Output "docx=$targetDocx"
Write-Output "pdf=$targetPdf"
Write-Output 'done'
