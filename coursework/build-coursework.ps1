# =====================================================================
#  Сборка пояснительной записки курсового проекта в формате .docx
#  Требования: A4, поля 3/2/1,5/2,5 см, Times New Roman 14 пт,
#  полуторный интервал, нумерация страниц, подписи рисунков и таблиц.
# =====================================================================

param([int]$MaxBlocks = 0, [string]$OutDocxOverride = '', [string]$Phase = 'full')

$ErrorActionPreference = 'Stop'

$root = 'C:\Users\froggy\OneDrive\Desktop\gaz'
$outDocx = Join-Path $root 'Курсовая_Газпромнефть_ИТО.docx'
if ($OutDocxOverride -ne '') { $outDocx = $OutDocxOverride }
$outPdf = Join-Path $root 'docs\Курсовая_Газпромнефть_ИТО.pdf'

$wdAlignLeft = 0
$wdAlignCenter = 1
$wdAlignRight = 2
$wdAlignJustify = 3
$wdLineSingle = 0
$wdLineOneAndHalf = 1
$wdPageBreak = 7
$wdFieldPage = 33
$wdStatisticPages = 2
$wdFormatDocx = 16
$wdFormatPdf = 17
$wdStyleNormal = -1
$wdStyleHeading1 = -2
$wdStyleHeading2 = -3

# ---------------------------------------------------------------------
#  Чтение содержимого
# ---------------------------------------------------------------------
$blocks = @()
foreach ($name in @('content-01-intro.json', 'content-02-ch1.json', 'content-03-ch2.json', 'content-04-final.json')) {
    $path = Join-Path $root (Join-Path 'coursework' $name)
    $json = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8) | ConvertFrom-Json
    foreach ($block in $json.blocks) { $blocks += $block }
}
Write-Output "blocks=$($blocks.Count)"

# ---------------------------------------------------------------------
#  Word
# ---------------------------------------------------------------------
$word = New-Object -ComObject Word.Application
$word.Visible = $false
$word.ScreenUpdating = $false
$word.DisplayAlerts = 0
$doc = $word.Documents.Add()
$sel = $word.Selection

$ps = $doc.PageSetup
$ps.PageWidth = $word.CentimetersToPoints(21)
$ps.PageHeight = $word.CentimetersToPoints(29.7)
$ps.TopMargin = $word.CentimetersToPoints(2)
$ps.BottomMargin = $word.CentimetersToPoints(2)
$ps.LeftMargin = $word.CentimetersToPoints(3)
$ps.RightMargin = $word.CentimetersToPoints(1.5)
$ps.HeaderDistance = $word.CentimetersToPoints(1.25)
$ps.FooterDistance = $word.CentimetersToPoints(1)
$ps.DifferentFirstPageHeaderFooter = $true

function Set-Para {
    param(
        [int]$align = 0,
        [double]$size = 14,
        [bool]$bold = $false,
        [bool]$italic = $false,
        [double]$indent = 0,
        [double]$before = 0,
        [double]$after = 0,
        [int]$line = 0,
        [bool]$keepNext = $false
    )
    $script:sel.Style = $script:doc.Styles.Item($wdStyleNormal)
    $pf = $script:sel.ParagraphFormat
    $pf.Alignment = $align
    $pf.FirstLineIndent = $script:word.CentimetersToPoints($indent)
    $pf.SpaceBefore = $before
    $pf.SpaceAfter = $after
    $pf.LineSpacingRule = $line
    $pf.KeepWithNext = $keepNext
    $script:sel.Font.Name = 'Times New Roman'
    $script:sel.Font.Size = $size
    $script:sel.Font.Bold = $bold
    $script:sel.Font.Italic = $italic
    $script:sel.Font.Color = 0
}

# Вставляет листинг в одноклеточную таблицу: Word импортирует текстовый
# файл целиком и не зависает на длинных фрагментах кода. Длинные строки
# переносятся заранее, чтобы Word не рвал их произвольно.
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

function Add-CodeBox {
    param([string]$text, [double]$fontSize = 9)
    $clean = Wrap-Code -text $text -limit 84
    $tmp = Join-Path $env:TEMP ('listing_' + [guid]::NewGuid().ToString('N') + '.txt')
    [System.IO.File]::WriteAllText($tmp, $clean, (New-Object System.Text.UTF8Encoding($true)))

    Set-Para -align $wdAlignLeft -size 9 -before 0 -after 0 -line $wdLineSingle
    $script:sel.TypeParagraph()
    $table = $script:doc.Tables.Add($script:sel.Range, 1, 1)
    $table.Borders.InsideLineStyle = 1
    $table.Borders.OutsideLineStyle = 1
    $table.AllowAutoFit = $false
    $table.Rows.Item(1).AllowBreakAcrossPages = $true
    $table.TopPadding = 0
    $table.BottomPadding = 0
    $table.LeftPadding = 2
    $table.RightPadding = 2
    $table.Columns.Item(1).Width = $script:word.CentimetersToPoints(16.4)
    $cell = $table.Cell(1, 1)
    $cell.Range.InsertFile($tmp)
    $rng = $cell.Range
    $rng.Font.Name = 'Courier New'
    $rng.Font.Size = $fontSize
    $rng.Font.Color = 0
    $pf = $rng.ParagraphFormat
    $pf.LineSpacingRule = $wdLineSingle
    $pf.SpaceBefore = 0
    $pf.SpaceAfter = 0
    $pf.FirstLineIndent = 0
    $pf.Alignment = $wdAlignLeft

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

    $script:sel.EndKey(6) | Out-Null
    Set-Para -align $wdAlignLeft -size 4 -after 0 -line $wdLineSingle
    $script:sel.TypeParagraph()
}

# ---------------------------------------------------------------------
#  Стили
# ---------------------------------------------------------------------
$normal = $doc.Styles.Item($wdStyleNormal)
$normal.Font.Name = 'Times New Roman'
$normal.Font.Size = 14
$normal.Font.Color = 0
$npf = $normal.ParagraphFormat
$npf.LineSpacingRule = $wdLineOneAndHalf
$npf.SpaceBefore = 0
$npf.SpaceAfter = 0
$npf.FirstLineIndent = $word.CentimetersToPoints(1.25)
$npf.Alignment = $wdAlignJustify
$npf.WidowControl = $true

$h1 = $doc.Styles.Item($wdStyleHeading1)
$h1.Font.Name = 'Times New Roman'
$h1.Font.Size = 14
$h1.Font.Bold = $true
$h1.Font.Italic = $false
$h1.Font.Color = 0
$h1.Font.AllCaps = $false
$h1pf = $h1.ParagraphFormat
$h1pf.Alignment = $wdAlignCenter
$h1pf.FirstLineIndent = 0
$h1pf.SpaceBefore = 0
$h1pf.SpaceAfter = 12
$h1pf.LineSpacingRule = $wdLineOneAndHalf
$h1pf.PageBreakBefore = $true
$h1pf.KeepWithNext = $true

$h2 = $doc.Styles.Item($wdStyleHeading2)
$h2.Font.Name = 'Times New Roman'
$h2.Font.Size = 14
$h2.Font.Bold = $true
$h2.Font.Italic = $false
$h2.Font.Color = 0
$h2.Font.AllCaps = $false
$h2pf = $h2.ParagraphFormat
$h2pf.Alignment = $wdAlignLeft
$h2pf.FirstLineIndent = $word.CentimetersToPoints(1.25)
$h2pf.SpaceBefore = 12
$h2pf.SpaceAfter = 6
$h2pf.LineSpacingRule = $wdLineOneAndHalf
$h2pf.PageBreakBefore = $false
$h2pf.KeepWithNext = $true

for ($i = 1; $i -le $doc.Styles.Count; $i++) {
    $style = $doc.Styles.Item($i)
    $styleName = [string]$style.NameLocal
    if ($styleName -match '^(TOC|Оглавление)\s*[1-9]$') {
        $style.Font.Name = 'Times New Roman'
        $style.Font.Size = 14
        $style.Font.Color = 0
        $style.ParagraphFormat.LineSpacingRule = $wdLineOneAndHalf
        $style.ParagraphFormat.SpaceAfter = 6
        $style.ParagraphFormat.SpaceBefore = 0
        $style.ParagraphFormat.FirstLineIndent = 0
        $style.ParagraphFormat.Alignment = $wdAlignLeft
    }
}

# ---------------------------------------------------------------------
#  Основной цикл
# ---------------------------------------------------------------------
$sourceIndex = 0
$blockIndex = 0

foreach ($b in $blocks) {
    $blockIndex++
    if ($MaxBlocks -gt 0 -and $blockIndex -gt $MaxBlocks) { break }
    $sw = [System.Diagnostics.Stopwatch]::StartNew()
    $type = [string]$b.type
    switch ($type) {
        'center' {
            $size = 14; if ($null -ne $b.size) { $size = [double]$b.size }
            $after = 0; if ($null -ne $b.spaceAfter) { $after = [double]$b.spaceAfter }
            Set-Para -align $wdAlignCenter -size $size -bold ([bool]$b.bold) -italic ([bool]$b.italic) -after $after -line $wdLineSingle
            $sel.TypeText([string]$b.text)
            $sel.TypeParagraph()
        }
        'left' {
            $size = 14; if ($null -ne $b.size) { $size = [double]$b.size }
            $after = 0; if ($null -ne $b.spaceAfter) { $after = [double]$b.spaceAfter }
            Set-Para -align $wdAlignLeft -size $size -bold ([bool]$b.bold) -italic ([bool]$b.italic) -after $after -line $wdLineSingle
            $sel.TypeText([string]$b.text)
            $sel.TypeParagraph()
        }
        'right' {
            $size = 14; if ($null -ne $b.size) { $size = [double]$b.size }
            $after = 0; if ($null -ne $b.spaceAfter) { $after = [double]$b.spaceAfter }
            Set-Para -align $wdAlignRight -size $size -bold ([bool]$b.bold) -italic ([bool]$b.italic) -after $after -line $wdLineSingle
            $sel.TypeText([string]$b.text)
            $sel.TypeParagraph()
        }
        'spacer' {
            $lines = 1; if ($null -ne $b.lines) { $lines = [int]$b.lines }
            for ($i = 0; $i -lt $lines; $i++) {
                Set-Para -align $wdAlignLeft -size 14 -line $wdLineSingle
                $sel.TypeParagraph()
            }
        }
        'pagebreak' {
            $sel.InsertBreak($wdPageBreak)
        }
        'toc' {
            $rng = $sel.Range
            $toc = $doc.TablesOfContents.Add($rng, $true, 1, 2, $true, '', $true, $true)
            $toc.UseHyperlinks = $true
            $toc.RightAlignPageNumbers = $true
            $sel.SetRange($toc.Range.End, $toc.Range.End)
            $sel.Collapse(0)
        }
        'h1' {
            $sel.Style = $doc.Styles.Item($wdStyleHeading1)
            $sel.TypeText([string]$b.text)
            $sel.TypeParagraph()
        }
        'h2' {
            $sel.Style = $doc.Styles.Item($wdStyleHeading2)
            $sel.TypeText([string]$b.text)
            $sel.TypeParagraph()
        }
        'p' {
            Set-Para -align $wdAlignJustify -size 14 -indent 1.25 -line $wdLineOneAndHalf
            $sel.TypeText([string]$b.text)
            $sel.TypeParagraph()
        }
        'bullet' {
            Set-Para -align $wdAlignJustify -size 14 -indent 1.25 -line $wdLineOneAndHalf
            $sel.TypeText([string]('– ' + $b.text))
            $sel.TypeParagraph()
        }
        'source' {
            $sourceIndex++
            Set-Para -align $wdAlignJustify -size 14 -indent 1.25 -after 0 -line $wdLineOneAndHalf
            $sel.TypeText([string]("$sourceIndex. " + $b.text))
            $sel.TypeParagraph()
        }
        'figure' {
            $imagePath = Join-Path $root ([string]$b.path)
            $widthCm = 15.0; if ($null -ne $b.widthCm) { $widthCm = [double]$b.widthCm }
            Set-Para -align $wdAlignCenter -size 14 -before 8 -after 0 -line $wdLineSingle -keepNext $true
            $shape = $sel.InlineShapes.AddPicture($imagePath, $false, $true)
            $shape.LockAspectRatio = -1
            $shape.Width = $word.CentimetersToPoints($widthCm)
            $sel.TypeParagraph()
            Set-Para -align $wdAlignCenter -size 14 -after 12 -line $wdLineSingle
            $sel.TypeText([string]$b.caption)
            $sel.TypeParagraph()
        }
        'table' {
            $rows = $b.rows.Count
            $cols = $b.headers.Count
            $fontSize = 9; if ($null -ne $b.fontSize) { $fontSize = [double]$b.fontSize }

            Set-Para -align $wdAlignLeft -size 14 -before 8 -after 2 -line $wdLineSingle -keepNext $true
            $sel.TypeText([string]$b.caption)
            $sel.TypeParagraph()

            $table = $doc.Tables.Add($sel.Range, $rows + 1, $cols)
            $table.Borders.InsideLineStyle = 1
            $table.Borders.OutsideLineStyle = 1
            $table.Rows.Alignment = 1
            $table.Rows.AllowBreakAcrossPages = $false
            $table.AllowAutoFit = $false
            $table.Rows.Item(1).HeadingFormat = $true

            for ($c = 1; $c -le $cols; $c++) {
                if ($null -ne $b.widthsCm) {
                    $table.Columns.Item($c).Width = $word.CentimetersToPoints([double]$b.widthsCm[$c - 1])
                }
                $cell = $table.Cell(1, $c)
                $cell.Range.Text = [string]$b.headers[$c - 1]
                $cell.Range.Font.Name = 'Times New Roman'
                $cell.Range.Font.Size = $fontSize
                $cell.Range.Font.Bold = $true
                $cell.Range.Font.Color = 0
                $cpf = $cell.Range.ParagraphFormat
                $cpf.Alignment = $wdAlignCenter
                $cpf.FirstLineIndent = 0
                $cpf.SpaceBefore = 0
                $cpf.SpaceAfter = 0
                $cpf.LineSpacingRule = $wdLineSingle
                $cell.VerticalAlignment = 1
                $cell.Shading.BackgroundPatternColor = 16315114
            }

            for ($r = 1; $r -le $rows; $r++) {
                for ($c = 1; $c -le $cols; $c++) {
                    $cell = $table.Cell($r + 1, $c)
                    $cell.Range.Text = [string]$b.rows[$r - 1][$c - 1]
                    $cell.Range.Font.Name = 'Times New Roman'
                    $cell.Range.Font.Size = $fontSize
                    $cell.Range.Font.Bold = $false
                    $cell.Range.Font.Color = 0
                    $cpf = $cell.Range.ParagraphFormat
                    $cpf.Alignment = $wdAlignLeft
                    $cpf.FirstLineIndent = 0
                    $cpf.SpaceBefore = 0
                    $cpf.SpaceAfter = 0
                    $cpf.LineSpacingRule = $wdLineSingle
                    $cell.VerticalAlignment = 1
                }
            }

            $sel.EndKey(6) | Out-Null
            Set-Para -align $wdAlignLeft -size 4 -after 4 -line $wdLineSingle
            $sel.TypeParagraph()
        }
        'code' {
            Add-CodeBox -text ([string]$b.text) -fontSize 9
        }
        default {
            Write-Output "unknown block: $type"
        }
    }
    $sw.Stop()
    if ($sw.ElapsedMilliseconds -gt 1500) {
        Write-Output "slow block $blockIndex type=$type ms=$($sw.ElapsedMilliseconds)"
    }
    if ($blockIndex % 10 -eq 0) {
        Write-Output "progress $blockIndex / $($blocks.Count)"
    }
}

# ---------------------------------------------------------------------
#  Приложения
# ---------------------------------------------------------------------
if ($MaxBlocks -eq 0 -and $Phase -eq 'full') {

function Add-AppendixTitle($letter, $title) {
    $script:sel.Style = $script:doc.Styles.Item($wdStyleHeading1)
    $script:sel.TypeText("ПРИЛОЖЕНИЕ $letter")
    $script:sel.TypeParagraph()
    Set-Para -align $wdAlignCenter -size 14 -bold $false -after 12 -line $wdLineSingle
    $script:sel.TypeText($title)
    $script:sel.TypeParagraph()
}

function Add-CodeBlock($text) {
    Add-CodeBox -text $text -fontSize 9
}

$codeDir = Join-Path $root 'GazpromNeftITO'
$authCode = [System.IO.File]::ReadAllText((Join-Path $codeDir 'Data\AuthService.cs'), [System.Text.Encoding]::UTF8)
$rightsCode = [System.IO.File]::ReadAllText((Join-Path $codeDir 'Logic\AuthorizationService.cs'), [System.Text.Encoding]::UTF8)
Add-AppendixTitle 'А' 'Листинг классов авторизации и проверки прав'
Add-CodeBlock ("// Data/AuthService.cs`n" + $authCode.TrimEnd())
Add-CodeBlock ("// Logic/AuthorizationService.cs`n" + $rightsCode.TrimEnd())

$equipmentLines = [System.IO.File]::ReadAllLines((Join-Path $codeDir 'Data\EquipmentService.cs'), [System.Text.Encoding]::UTF8)
$partOne = $equipmentLines[0..59]
$partTwo = $equipmentLines[187..238]
$equipmentFragment = ($partOne -join "`n") + "`n`n            ...`n`n" + ($partTwo -join "`n")
Add-AppendixTitle 'Б' 'Листинг фрагмента сервиса оборудования'
Add-CodeBlock ("// Data/EquipmentService.cs (фрагмент)`n" + $equipmentFragment)

$sqlText = [System.IO.File]::ReadAllText((Join-Path $root 'sql\database.sql'), [System.Text.Encoding]::UTF8)
$tables = @('Employees', 'Equipment', 'Repair_History', 'Movement_Log')
$sqlParts = @()
foreach ($t in $tables) {
    $pattern = 'CREATE TABLE `' + $t + '`[\s\S]*?;'
    $match = [regex]::Match($sqlText, $pattern)
    if ($match.Success) { $sqlParts += $match.Value }
}
Add-AppendixTitle 'В' 'SQL-скрипт создания основных таблиц'
Add-CodeBlock ("-- Фрагмент скрипта sql/database.sql`n" + ($sqlParts -join "`n`n"))

}

# ---------------------------------------------------------------------
#  Номера страниц
# ---------------------------------------------------------------------
if ($Phase -eq 'full') {
    $footer = $doc.Sections.Item(1).Footers.Item(1)
    $footer.Range.ParagraphFormat.Alignment = $wdAlignCenter
    $footer.Range.ParagraphFormat.FirstLineIndent = 0
    $footer.Range.ParagraphFormat.SpaceBefore = 0
    $footer.Range.ParagraphFormat.SpaceAfter = 0
    $footer.Range.Font.Name = 'Times New Roman'
    $footer.Range.Font.Size = 12
    $footer.Range.Fields.Add($footer.Range, $wdFieldPage) | Out-Null

    $doc.Fields.Update() | Out-Null
    if ($doc.TablesOfContents.Count -gt 0) {
        $doc.TablesOfContents.Item(1).Update()
    }
    $doc.Repaginate()
    $pages = $doc.ComputeStatistics($wdStatisticPages)
    Write-Output "pages=$pages"
}

# Сохраняем во временную папку: запись напрямую в синхронизируемую
# папку OneDrive приводит к зависанию SaveAs2 в Word.
$tempDocx = Join-Path $env:TEMP 'course-build.docx'
$tempPdf = Join-Path $env:TEMP 'course-build.pdf'
$word.ScreenUpdating = $true
if (Test-Path $tempDocx) { Remove-Item $tempDocx -Force }
$doc.SaveAs2($tempDocx, $wdFormatDocx)

if ($MaxBlocks -eq 0 -and $Phase -eq 'full') {
    if (Test-Path $tempPdf) { Remove-Item $tempPdf -Force }
    $doc.ExportAsFixedFormat($tempPdf, $wdFormatPdf)
}

$doc.Close(0)
$word.Quit()
[System.Runtime.InteropServices.Marshal]::ReleaseComObject($sel) | Out-Null
[System.Runtime.InteropServices.Marshal]::ReleaseComObject($doc) | Out-Null
[System.Runtime.InteropServices.Marshal]::ReleaseComObject($word) | Out-Null
[GC]::Collect()

if (Test-Path $outDocx) { Remove-Item $outDocx -Force }
Copy-Item $tempDocx $outDocx -Force
if ($MaxBlocks -eq 0 -and $Phase -eq 'full') {
    if (Test-Path $outPdf) { Remove-Item $outPdf -Force }
    Copy-Item $tempPdf $outPdf -Force
}

Write-Output "pages=$pages"
Write-Output "docx=$outDocx"
Write-Output "pdf=$outPdf"
Write-Output 'done'
