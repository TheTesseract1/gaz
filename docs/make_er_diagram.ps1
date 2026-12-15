# =====================================================================
#  Генерация ER-диаграммы базы данных isp-41_kaydash_av_DATA_BASE.
#  Результат: docs/er-diagram.png и docs/er-diagram.pdf
#  Скрипт использует только System.Drawing из состава Windows.
# =====================================================================

Add-Type -AssemblyName System.Drawing

$outDir = Join-Path $PSScriptRoot "..\docs"
New-Item -ItemType Directory -Force -Path $outDir | Out-Null

$canvasWidth = 1460
$canvasHeight = 1220
$boxWidth = 330
$headerHeight = 28
$rowHeight = 17

$tables = @(
    @{ Name = 'Departments';       X = 30;  Y = 40;   Rows = @(
        @('PK','id_dept','int'), @('','dept_name','varchar(100)')) },
    @{ Name = 'Positions';         X = 30;  Y = 170;  Rows = @(
        @('PK','id_pos','int'), @('','pos_name','varchar(100)')) },
    @{ Name = 'Categories';        X = 30;  Y = 300;  Rows = @(
        @('PK','id_cat','int'), @('','cat_name','varchar(100)')) },
    @{ Name = 'Manufacturers';     X = 30;  Y = 430;  Rows = @(
        @('PK','id_manuf','int'), @('','manuf_name','varchar(100)')) },
    @{ Name = 'Suppliers';         X = 30;  Y = 560;  Rows = @(
        @('PK','id_supplier','int'), @('','supplier_name','varchar(150)'),
        @('','contact_person','varchar(100)'), @('','phone','varchar(20)'),
        @('','email','varchar(100)'), @('','inn','varchar(12)')) },
    @{ Name = 'Software_Licenses'; X = 30;  Y = 730;  Rows = @(
        @('PK','id_soft','int'), @('','soft_name','varchar(150)'),
        @('','license_key','varchar(100)'), @('','exp_date','date')) },
    @{ Name = 'Statuses';          X = 30;  Y = 870;  Rows = @(
        @('PK','id_status','int'), @('','status_name','varchar(50)')) },
    @{ Name = 'Locations';         X = 30;  Y = 1000; Rows = @(
        @('PK','id_loc','int'), @('','room_number','varchar(10)'),
        @('','description','varchar(100)')) },

    @{ Name = 'Employees';         X = 430; Y = 40;   Rows = @(
        @('PK','id_emp','int'), @('','first_name','varchar(45)'),
        @('','last_name','varchar(45)'), @('','patronymic','varchar(45)'),
        @('FK','id_dept','int'), @('FK','id_pos','int'),
        @('','phone','varchar(20)'), @('','email','varchar(100)'),
        @('','password','varchar(100)')) },
    @{ Name = 'Models';            X = 430; Y = 300;  Rows = @(
        @('PK','id_model','int'), @('','model_name','varchar(150)'),
        @('FK','id_manuf','int'), @('FK','id_cat','int'),
        @('','specifications','text')) },
    @{ Name = 'Purchase_Contracts'; X = 430; Y = 560; Rows = @(
        @('PK','id_contract','int'), @('','contract_num','varchar(50)'),
        @('','contract_date','date'), @('FK','id_supplier','int')) },
    @{ Name = 'Repair_History';    X = 430; Y = 760;  Rows = @(
        @('PK','id_repair','int'), @('FK','id_equip','int'),
        @('','fault_description','text'), @('','repair_cost','decimal(10,2)'),
        @('','repair_date','date')) },
    @{ Name = 'Installed_Software'; X = 430; Y = 980; Rows = @(
        @('PK','id_install','int'), @('FK','id_equip','int'),
        @('FK','id_soft','int'), @('','install_date','date')) },

    @{ Name = 'Equipment';         X = 880; Y = 420;  Rows = @(
        @('PK','id_equip','int'), @('','inv_num','varchar(50)'),
        @('','serial_num','varchar(50)'), @('FK','id_model','int'),
        @('FK','id_status','int'), @('FK','id_contract','int')) },
    @{ Name = 'Movement_Log';      X = 980; Y = 760;  Rows = @(
        @('PK','id_move','int'), @('FK','id_equip','int'),
        @('FK','id_emp','int'), @('FK','id_loc','int'),
        @('','move_date','date'), @('','return_date','date')) }
)

$bitmap = New-Object System.Drawing.Bitmap($canvasWidth, $canvasHeight)
$graphics = [System.Drawing.Graphics]::FromImage($bitmap)
$graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$graphics.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAlias
$graphics.Clear([System.Drawing.Color]::White)

$headerBrush   = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(11, 74, 143))
$bodyBrush     = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
$pkBrush       = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 244, 204))
$borderPen     = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(124, 150, 173), 1.2)
$linkPen       = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(0, 121, 194), 1.6)
$arrowBrush    = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(0, 121, 194))
$titleFont     = New-Object System.Drawing.Font('Segoe UI', 11, [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)
$attrFont      = New-Object System.Drawing.Font('Consolas', 10.5, [System.Drawing.FontStyle]::Regular, [System.Drawing.GraphicsUnit]::Pixel)
$attrBoldFont  = New-Object System.Drawing.Font('Consolas', 10.5, [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)
$legendFont    = New-Object System.Drawing.Font('Segoe UI', 12, [System.Drawing.FontStyle]::Regular, [System.Drawing.GraphicsUnit]::Pixel)
$legendTitle   = New-Object System.Drawing.Font('Segoe UI', 15, [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)
$labelFont     = New-Object System.Drawing.Font('Segoe UI', 9, [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)
$textBrush     = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(28, 43, 58))
$whiteBrush    = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
$mutedBrush    = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(91, 107, 122))

function Get-TableHeight($table) {
    return $headerHeight + $table.Rows.Count * $rowHeight
}

function Draw-Table($table) {
    $height = Get-TableHeight $table
    $rect = New-Object System.Drawing.RectangleF($table.X, $table.Y, $boxWidth, $height)

    $graphics.FillRectangle($bodyBrush, $rect)
    $graphics.DrawRectangle($borderPen, $rect.X, $rect.Y, $rect.Width, $rect.Height)

    $headerRect = New-Object System.Drawing.RectangleF($table.X, $table.Y, $boxWidth, $headerHeight)
    $graphics.FillRectangle($headerBrush, $headerRect)
    $graphics.DrawString($table.Name, $titleFont, $whiteBrush, ($table.X + 8), ($table.Y + 7))

    for ($i = 0; $i -lt $table.Rows.Count; $i++) {
        $row = $table.Rows[$i]
        $rowTop = $table.Y + $headerHeight + $i * $rowHeight
        $rowLeft = $table.X + 1
        $rowWidth = $boxWidth - 2
        $rowRect = New-Object System.Drawing.RectangleF($rowLeft, $rowTop, $rowWidth, $rowHeight)

        if ($row[0] -eq 'PK') {
            $graphics.FillRectangle($pkBrush, $rowRect)
        }

        $font = if ($row[0] -ne '') { $attrBoldFont } else { $attrFont }
        $graphics.DrawString($row[0], $font, $mutedBrush, ($table.X + 8), ($rowTop + 2))
        $graphics.DrawString($row[1], $font, $textBrush, ($table.X + 36), ($rowTop + 2))
        $graphics.DrawString($row[2], $attrFont, $mutedBrush, ($table.X + 190), ($rowTop + 2))
    }
}

function Draw-Link {
    param([System.Drawing.PointF[]]$Points)

    for ($i = 0; $i -lt $Points.Count - 1; $i++) {
        $graphics.DrawLine($linkPen, $Points[$i], $Points[$i + 1])
    }

    $end = $Points[$Points.Count - 1]
    $prev = $Points[$Points.Count - 2]
    $dx = $end.X - $prev.X
    $dy = $end.Y - $prev.Y
    $length = [Math]::Sqrt($dx * $dx + $dy * $dy)

    if ($length -gt 0) {
        $ux = $dx / $length
        $uy = $dy / $length
        $size = 7
        $left = New-Object System.Drawing.PointF(($end.X - $ux * $size - $uy * $size * 0.55), ($end.Y - $uy * $size + $ux * $size * 0.55))
        $right = New-Object System.Drawing.PointF(($end.X - $ux * $size + $uy * $size * 0.55), ($end.Y - $uy * $size - $ux * $size * 0.55))
        $graphics.FillPolygon($arrowBrush, @($end, $left, $right))
    }

    $start = $Points[0]
    $second = $Points[1]
    $sdx = $second.X - $start.X
    $sdy = $second.Y - $start.Y
    $slen = [Math]::Sqrt($sdx * $sdx + $sdy * $sdy)

    if ($slen -gt 0) {
        $labelX = $start.X + $sdx / $slen * 6 - 3
        $labelY = $start.Y + $sdy / $slen * 6 - 12
        $graphics.DrawString('1', $labelFont, $mutedBrush, $labelX, $labelY)
    }

    if ($length -gt 0) {
        $labelX = $end.X - $dx / $length * 16 - 5
        $labelY = $end.Y - $dy / $length * 16 - 12
        $graphics.DrawString('N', $labelFont, $mutedBrush, $labelX, $labelY)
    }
}

# --- Таблицы ---
foreach ($table in $tables) {
    Draw-Table $table
}

# --- Связи (поверх таблиц, чтобы были видны стрелки) ---
Draw-Link @((New-Object System.Drawing.PointF(360, 70)), (New-Object System.Drawing.PointF(430, 70)))
Draw-Link @((New-Object System.Drawing.PointF(360, 200)), (New-Object System.Drawing.PointF(395, 200)), (New-Object System.Drawing.PointF(395, 100)), (New-Object System.Drawing.PointF(430, 100)))
Draw-Link @((New-Object System.Drawing.PointF(360, 330)), (New-Object System.Drawing.PointF(430, 330)))
Draw-Link @((New-Object System.Drawing.PointF(360, 460)), (New-Object System.Drawing.PointF(400, 460)), (New-Object System.Drawing.PointF(400, 390)), (New-Object System.Drawing.PointF(430, 390)))
Draw-Link @((New-Object System.Drawing.PointF(360, 590)), (New-Object System.Drawing.PointF(430, 590)))
Draw-Link @((New-Object System.Drawing.PointF(360, 760)), (New-Object System.Drawing.PointF(385, 760)), (New-Object System.Drawing.PointF(385, 1030)), (New-Object System.Drawing.PointF(430, 1030)))
Draw-Link @((New-Object System.Drawing.PointF(360, 900)), (New-Object System.Drawing.PointF(810, 900)), (New-Object System.Drawing.PointF(810, 520)), (New-Object System.Drawing.PointF(880, 520)))
Draw-Link @((New-Object System.Drawing.PointF(195, 1079)), (New-Object System.Drawing.PointF(195, 1160)), (New-Object System.Drawing.PointF(930, 1160)), (New-Object System.Drawing.PointF(930, 850)), (New-Object System.Drawing.PointF(980, 850)))
Draw-Link @((New-Object System.Drawing.PointF(760, 360)), (New-Object System.Drawing.PointF(840, 360)), (New-Object System.Drawing.PointF(840, 460)), (New-Object System.Drawing.PointF(880, 460)))
Draw-Link @((New-Object System.Drawing.PointF(760, 190)), (New-Object System.Drawing.PointF(820, 190)), (New-Object System.Drawing.PointF(820, 820)), (New-Object System.Drawing.PointF(980, 820)))
Draw-Link @((New-Object System.Drawing.PointF(760, 650)), (New-Object System.Drawing.PointF(1050, 650)), (New-Object System.Drawing.PointF(1050, 550)))
Draw-Link @((New-Object System.Drawing.PointF(930, 550)), (New-Object System.Drawing.PointF(930, 800)), (New-Object System.Drawing.PointF(760, 800)))
Draw-Link @((New-Object System.Drawing.PointF(1100, 550)), (New-Object System.Drawing.PointF(1100, 760)))
Draw-Link @((New-Object System.Drawing.PointF(1220, 500)), (New-Object System.Drawing.PointF(1360, 500)), (New-Object System.Drawing.PointF(1360, 1030)), (New-Object System.Drawing.PointF(760, 1030)))

# --- Легенда ---
$legendX = 880
$legendY = 40
$legendRect = New-Object System.Drawing.RectangleF($legendX, $legendY, 520, 132)
$graphics.FillRectangle($bodyBrush, $legendRect)
$graphics.DrawRectangle($borderPen, $legendRect.X, $legendRect.Y, $legendRect.Width, $legendRect.Height)
$graphics.DrawString('ER-диаграмма базы данных', $legendTitle, $headerBrush, ($legendX + 14), ($legendY + 10))
$graphics.DrawString('Газпромнефть ИТО · учёт оборудования', $legendFont, $mutedBrush, ($legendX + 14), ($legendY + 34))

$legendRow = $legendY + 62
$pkRect = New-Object System.Drawing.RectangleF(($legendX + 14), $legendRow, 22, 14)
$graphics.FillRectangle($pkBrush, $pkRect)
$graphics.DrawString('PK — первичный ключ, FK — внешний ключ', $legendFont, $textBrush, ($legendX + 44), ($legendRow - 3))

$graphics.DrawLine($linkPen, ($legendX + 14), ($legendRow + 30), ($legendX + 74), ($legendRow + 30))
$arrowEnd = New-Object System.Drawing.PointF(($legendX + 82), ($legendRow + 30))
$arrowLeft = New-Object System.Drawing.PointF(($legendX + 72), ($legendRow + 25))
$arrowRight = New-Object System.Drawing.PointF(($legendX + 72), ($legendRow + 35))
$graphics.FillPolygon($arrowBrush, @($arrowEnd, $arrowLeft, $arrowRight))
$graphics.DrawString('1 — N  связь «один ко многим»', $legendFont, $textBrush, ($legendX + 94), ($legendRow + 22))

# --- Сохранение ---
$pngPath = Join-Path $outDir 'er-diagram.png'
$jpgPath = Join-Path $outDir 'er-diagram.jpg'
$bitmap.Save($pngPath, [System.Drawing.Imaging.ImageFormat]::Png)

$jpegCodec = [System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() |
    Where-Object { $_.MimeType -eq 'image/jpeg' }
$encoderParams = New-Object System.Drawing.Imaging.EncoderParameters(1)
$encoderParams.Param[0] = New-Object System.Drawing.Imaging.EncoderParameter(
    [System.Drawing.Imaging.Encoder]::Quality, [long]93)
$bitmap.Save($jpgPath, $jpegCodec, $encoderParams)

$graphics.Dispose()
$bitmap.Dispose()

# --- Минимальный PDF с встроенным JPEG ---
$jpegBytes = [System.IO.File]::ReadAllBytes($jpgPath)
$pageWidth = 1190
$pageHeight = [int][Math]::Round($pageWidth * $canvasHeight / $canvasWidth)

$pdfPath = Join-Path $outDir 'er-diagram.pdf'
$stream = New-Object System.IO.MemoryStream
$writer = New-Object System.IO.BinaryWriter($stream)

function Write-Ascii([string]$text) {
    $writer.Write([System.Text.Encoding]::ASCII.GetBytes($text))
}

$offsets = @{}
Write-Ascii "%PDF-1.4`n"

$offsets[1] = $stream.Position
Write-Ascii "1 0 obj`n<< /Type /Catalog /Pages 2 0 R >>`nendobj`n"

$offsets[2] = $stream.Position
Write-Ascii "2 0 obj`n<< /Type /Pages /Kids [3 0 R] /Count 1 >>`nendobj`n"

$offsets[3] = $stream.Position
Write-Ascii "3 0 obj`n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 $pageWidth $pageHeight] /Resources << /XObject << /Im0 4 0 R >> >> /Contents 5 0 R >>`nendobj`n"

$offsets[4] = $stream.Position
Write-Ascii "4 0 obj`n<< /Type /XObject /Subtype /Image /Width $canvasWidth /Height $canvasHeight /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length $($jpegBytes.Length) >>`nstream`n"
$writer.Write($jpegBytes)
Write-Ascii "`nendstream`nendobj`n"

$content = "q $pageWidth 0 0 $pageHeight 0 0 cm /Im0 Do Q"
$contentBytes = [System.Text.Encoding]::ASCII.GetBytes($content)
$offsets[5] = $stream.Position
Write-Ascii "5 0 obj`n<< /Length $($contentBytes.Length) >>`nstream`n"
$writer.Write($contentBytes)
Write-Ascii "`nendstream`nendobj`n"

$xrefOffset = $stream.Position
Write-Ascii "xref`n0 6`n0000000000 65535 f `n"
for ($i = 1; $i -le 5; $i++) {
    Write-Ascii ($offsets[$i].ToString('0000000000') + " 00000 n `n")
}
Write-Ascii "trailer`n<< /Size 6 /Root 1 0 R >>`nstartxref`n$xrefOffset`n%%EOF`n"

$writer.Flush()
[System.IO.File]::WriteAllBytes($pdfPath, $stream.ToArray())
$writer.Dispose()
$stream.Dispose()

Remove-Item $jpgPath -Force
Get-ChildItem $outDir | Select-Object Name, Length
