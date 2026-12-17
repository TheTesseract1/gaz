# =====================================================================
#  Генерация схем для пояснительной записки курсового проекта.
#  Результат: docs/functional-diagram.png, docs/architecture-diagram.png
# =====================================================================

Add-Type -AssemblyName System.Drawing

$outDir = $PSScriptRoot
$dark = [System.Drawing.Color]::FromArgb(11, 74, 143)
$accent = [System.Drawing.Color]::FromArgb(0, 121, 194)
$light = [System.Drawing.Color]::FromArgb(244, 247, 250)
$white = [System.Drawing.Color]::White
$textColor = [System.Drawing.Color]::FromArgb(28, 43, 58)
$muted = [System.Drawing.Color]::FromArgb(91, 107, 122)
$border = [System.Drawing.Color]::FromArgb(176, 196, 214)

$titleFont = New-Object System.Drawing.Font('Segoe UI', 28, [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)
$headFont = New-Object System.Drawing.Font('Segoe UI', 21, [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)
$bodyFont = New-Object System.Drawing.Font('Segoe UI', 17, [System.Drawing.FontStyle]::Regular, [System.Drawing.GraphicsUnit]::Pixel)
$smallFont = New-Object System.Drawing.Font('Segoe UI', 15, [System.Drawing.FontStyle]::Regular, [System.Drawing.GraphicsUnit]::Pixel)
$whiteHeadFont = New-Object System.Drawing.Font('Segoe UI', 22, [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)

function New-RoundedPath($x, $y, $w, $h, $r) {
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $r * 2
    $path.AddArc($x, $y, $d, $d, 180, 90)
    $path.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $path.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $path.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    return $path
}

function Draw-Box($g, $x, $y, $w, $h, $title, $lines, $fill, $titleColor, $bodyColor, $titleFont, $lineFont) {
    $path = New-RoundedPath $x $y $w $h 14
    $brush = New-Object System.Drawing.SolidBrush($fill)
    $pen = New-Object System.Drawing.Pen($border, 1.5)
    $g.FillPath($brush, $path)
    $g.DrawPath($pen, $path)
    $tb = New-Object System.Drawing.SolidBrush($titleColor)
    $bb = New-Object System.Drawing.SolidBrush($bodyColor)
    $g.DrawString($title, $titleFont, $tb, ($x + 18), ($y + 12))
    $yy = $y + 12 + $titleFont.GetHeight($g) + 8
    foreach ($line in $lines) {
        $g.DrawString($line, $lineFont, $bb, ($x + 18), $yy)
        $yy += $lineFont.GetHeight($g) + 4
    }
    $brush.Dispose(); $pen.Dispose(); $tb.Dispose(); $bb.Dispose(); $path.Dispose()
}

function Draw-Arrow($g, $x1, $y1, $x2, $y2, $color, $width) {
    $pen = New-Object System.Drawing.Pen($color, $width)
    $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::ArrowAnchor
    $g.DrawLine($pen, $x1, $y1, $x2, $y2)
    $pen.Dispose()
}

function Draw-Line($g, $x1, $y1, $x2, $y2, $color, $width) {
    $pen = New-Object System.Drawing.Pen($color, $width)
    $g.DrawLine($pen, $x1, $y1, $x2, $y2)
    $pen.Dispose()
}

# ---------------------------------------------------------------------
#  Функциональная схема
# ---------------------------------------------------------------------
$bmp = New-Object System.Drawing.Bitmap(1500, 1030)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::ClearTypeGridFit
$g.Clear($white)

$g.DrawString('Функциональная схема программного продукта', $titleFont, (New-Object System.Drawing.SolidBrush($dark)), 60, 24)

$modules = @(
    @{ Y = 92;  Title = 'Аутентификация и сессия'; Lines = @('Проверка электронной почты и пароля по таблице Employees', 'Определение роли по должности и отделу', 'Запрет регистрации, выход из системы') },
    @{ Y = 232; Title = 'Главная страница'; Lines = @('Сводка: оборудование, ремонты, сотрудники, лицензии', 'Последние ремонты и описание прав текущей роли', 'Быстрый переход в профильные разделы') },
    @{ Y = 372; Title = 'Оборудование'; Lines = @('Реестр техники с поиском, фильтрами и сортировкой', 'Добавление, изменение и удаление оборудования', 'Справочники: модели, статусы, договоры, поставщики, ПО') },
    @{ Y = 512; Title = 'Ремонты'; Lines = @('История неисправностей, стоимости и дат', 'Добавление, изменение и удаление записей', 'Статусы «В ремонте» и «В работе»') },
    @{ Y = 652; Title = 'Сотрудники'; Lines = @('Штат компании, должности и отделы', 'Добавление, изменение и удаление для начальника отдела', 'Поиск по ФИО, почте, должности; фильтр по отделу') },
    @{ Y = 792; Title = 'Справочники'; Lines = @('Просмотр всех 15 таблиц базы данных', 'Обновление данных без изменения структуры', 'Доступ для всех авторизованных сотрудников') }
)

$rootX = 50; $rootY = 410; $rootW = 340; $rootH = 140
$spineX = 440
Draw-Box $g $rootX $rootY $rootW $rootH 'Программный продукт' @('«Газпромнефть ИТО»', 'учёт техники отдела', 'поддержки рабочих мест') $dark $white $white $whiteHeadFont $bodyFont
Draw-Line $g ($rootX + $rootW) ($rootY + $rootH / 2) $spineX ($rootY + $rootH / 2) $accent 3
Draw-Line $g $spineX 110 $spineX 960 $accent 3
foreach ($m in $modules) {
    Draw-Line $g $spineX ($m.Y + 55) 520 ($m.Y + 55) $accent 3
    Draw-Box $g 520 $m.Y 920 125 $m.Title $m.Lines $light $dark $textColor $headFont $smallFont
}
Draw-Arrow $g $spineX 960 520 960 $accent 3
Draw-Box $g 520 925 920 75 'СУБД MySQL 8.0' @('База isp-41_kaydash_av_DATA_BASE · 15 таблиц') $dark $white $white $headFont $smallFont

$bmp.Save((Join-Path $outDir 'functional-diagram.png'), [System.Drawing.Imaging.ImageFormat]::Png)
$g.Dispose(); $bmp.Dispose()

# ---------------------------------------------------------------------
#  Архитектурная схема
# ---------------------------------------------------------------------
$bmp = New-Object System.Drawing.Bitmap(1500, 900)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::ClearTypeGridFit
$g.Clear($white)

$g.DrawString('Структурная схема программного продукта', $titleFont, (New-Object System.Drawing.SolidBrush($dark)), 60, 24)

$layers = @(
    @{ Y = 90;  Title = 'Уровень представления (WPF)'; Lines = @('MainWindow · LoginPage · HomePage · EquipmentPage', 'RepairsPage · EmployeesPage · ReferencesPage · EntityEditWindow') },
    @{ Y = 230; Title = 'Уровень бизнес-логики'; Lines = @('Session · AuthorizationService · AppServices (внедрение зависимостей)', 'Messages · проверка прав в интерфейсе и в сервисах') },
    @{ Y = 370; Title = 'Уровень доступа к данным'; Lines = @('Db · AuthService · EmployeeService · EquipmentService', 'EquipmentDictionaryService · RepairService · ReferenceService') },
    @{ Y = 510; Title = 'Модели данных'; Lines = @('Employee · EquipmentItem · RepairItem · LookupItem · ReferenceTableInfo') },
    @{ Y = 650; Title = 'СУБД MySQL 8.0'; Lines = @('isp-41_kaydash_av_DATA_BASE · 15 таблиц · внешние ключи · UTF-8 (utf8mb4)') }
)
foreach ($l in $layers) {
    $fill = if ($l.Title -match 'СУБД') { $dark } else { $light }
    $tc = if ($l.Title -match 'СУБД') { $white } else { $dark }
    $bc = if ($l.Title -match 'СУБД') { $white } else { $textColor }
    Draw-Box $g 100 $l.Y 1300 110 $l.Title $l.Lines $fill $tc $bc $headFont $bodyFont
}
Draw-Arrow $g 750 200 750 228 $accent 3
Draw-Arrow $g 750 340 750 368 $accent 3
Draw-Arrow $g 750 480 750 508 $accent 3
Draw-Arrow $g 750 620 750 648 $accent 3

$driverFont = New-Object System.Drawing.Font('Segoe UI', 16, [System.Drawing.FontStyle]::Italic, [System.Drawing.GraphicsUnit]::Pixel)
$g.DrawString('Доступ к СУБД — через MySqlConnector 2.6.2', $driverFont, (New-Object System.Drawing.SolidBrush($muted)), 100, 790)
$g.DrawString('Слои связаны через интерфейсы; конкретные реализации создаются в AppServices', $driverFont, (New-Object System.Drawing.SolidBrush($muted)), 100, 825)

$bmp.Save((Join-Path $outDir 'architecture-diagram.png'), [System.Drawing.Imaging.ImageFormat]::Png)
$g.Dispose(); $bmp.Dispose()

Write-Output 'OK'
