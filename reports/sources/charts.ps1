# Generates PNG charts for the report from the CSV results using System.Windows.Forms.DataVisualization
Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Windows.Forms.DataVisualization
$ErrorActionPreference = "Stop"
$root = "C:\Users\Administrator\unity_labs"
$out = "$root\report\img"
New-Item -ItemType Directory -Force $out | Out-Null
$inv = [Globalization.CultureInfo]::InvariantCulture

function New-Chart([string]$title, [string]$yTitle, [int]$w = 900, [int]$h = 420) {
    $c = New-Object System.Windows.Forms.DataVisualization.Charting.Chart
    $c.Width = $w; $c.Height = $h; $c.BackColor = [Drawing.Color]::White
    $a = New-Object System.Windows.Forms.DataVisualization.Charting.ChartArea
    $a.AxisY.Title = $yTitle; $a.AxisX.Interval = 1; $a.AxisX.MajorGrid.Enabled = $false
    $a.AxisY.MajorGrid.LineColor = [Drawing.Color]::Gainsboro
    $a.AxisX.LabelStyle.Font = New-Object Drawing.Font("Segoe UI", 9)
    $c.ChartAreas.Add($a)
    $t = New-Object System.Windows.Forms.DataVisualization.Charting.Title; $t.Text = $title; $t.Font = New-Object Drawing.Font("Segoe UI", 12, [Drawing.FontStyle]::Bold)
    $c.Titles.Add($t)
    return $c
}
function Add-Series($chart, [string]$name, $labels, $values, [string]$type = "Column", $color = $null) {
    $s = New-Object System.Windows.Forms.DataVisualization.Charting.Series
    $s.Name = $name; $s.ChartType = $type; $s.IsValueShownAsLabel = ($type -eq "Column" -or $type -eq "Bar")
    if ($type -eq "Line") { $s.BorderWidth = 2 }
    if ($color) { $s.Color = $color }
    for ($i = 0; $i -lt $values.Count; $i++) { [void]$s.Points.AddXY([string]$labels[$i], [double]$values[$i]) }
    $s.LabelFormat = "0.##"
    $chart.Series.Add($s)
    if ($chart.Series.Count -gt 1 -and $chart.Legends.Count -eq 0) { $chart.Legends.Add((New-Object System.Windows.Forms.DataVisualization.Charting.Legend)) }
}
function Save($chart, $name) { $chart.SaveImage("$out\$name.png", "Png"); Write-Output "saved $name" }
$blue = [Drawing.Color]::FromArgb(70, 110, 190); $red = [Drawing.Color]::FromArgb(200, 80, 70); $green = [Drawing.Color]::FromArgb(70, 160, 90)

# ---------------- Lab 1 ----------------
$bad = Import-Csv "$root\Lab1_Profiling\Results\bad_frames.csv"; $good = Import-Csv "$root\Lab1_Profiling\Results\good_frames.csv"
$c = New-Chart "Лаб.1: время кадра до и после оптимизации" "мс" 1000 420
$c.ChartAreas[0].AxisX.Interval = 50; $c.ChartAreas[0].AxisX.Title = "кадр"
Add-Series $c "До (bad)" ($bad.frame) ($bad | % { [double]::Parse($_.ms, $inv) }) "Line" $red
Add-Series $c "После (good)" ($good.frame) ($good | % { [double]::Parse($_.ms, $inv) }) "Line" $green
Save $c "lab1_frametime"
function Read-Summary($p) { $h = @{}; Get-Content $p | % { $k, $v = $_ -split "=", 2; $h[$k] = $v }; $h }
$sb = Read-Summary "$root\Lab1_Profiling\Results\bad_summary.txt"; $sg = Read-Summary "$root\Lab1_Profiling\Results\good_summary.txt"
$c = New-Chart "Лаб.1: draw calls и SetPass" "количество"
Add-Series $c "До" @("Draw calls", "SetPass") @($sb.draw_calls, $sb.setpass) "Column" $red
Add-Series $c "После" @("Draw calls", "SetPass") @($sg.draw_calls, $sg.setpass) "Column" $green
Save $c "lab1_drawcalls"
$c = New-Chart "Лаб.1: GC-аллокации за кадр" "КБ/кадр" 600 380
Add-Series $c "GC" @("До", "После") @(([double]$sb.gc_bytes_per_frame / 1024), ([double]$sg.gc_bytes_per_frame / 1024)) "Column" $blue
Save $c "lab1_gc"

# ---------------- Lab 2 ----------------
$r2 = Import-Csv "$root\Lab2_Architecture\Results\results.csv"
function V($rows, $e, $v, $m) { [double]::Parse(($rows | ? { $_.experiment -eq $e -and $_.variant -eq $v -and $_.metric -eq $m }).value, $inv) }
$c = New-Chart "Лаб.2: самый длинный кадр при загрузке 6 текстур 2048x2048" "мс"
Add-Series $c "Кадр" @("Синхронно (Resources.Load)", "Асинхронно (корутина)") @((V $r2 loading sync_all_in_one_frame longest_frame_ms), (V $r2 loading async_coroutine longest_frame_ms)) "Column" $blue
Save $c "lab2_loading"
$c = New-Chart "Лаб.2: эффект паттернов и кэширования" "мс"
Add-Series $c "Без оптимизации" @("Кэш вычислений (мс/кадр)", "Пул: спавн (мс/кадр)", "Observer (мс/600 кадров)") @((V $r2 caching recompute_every_frame ms_per_frame), (V $r2 pooling instantiate_destroy avg_spawn_ms), (V $r2 observer polling_every_frame ms_600_frames)) "Column" $red
Add-Series $c "С оптимизацией" @("Кэш вычислений (мс/кадр)", "Пул: спавн (мс/кадр)", "Observer (мс/600 кадров)") @((V $r2 caching cached_30_frame_interval ms_per_frame), (V $r2 pooling object_pool avg_spawn_ms), (V $r2 observer event_driven ms_600_frames)) "Column" $green
Save $c "lab2_patterns"

# ---------------- Lab 3 ----------------
if (Test-Path "$root\Lab3_Graphics\Results\graphics.csv") {
    $g = Import-Csv "$root\Lab3_Graphics\Results\graphics.csv"
    $labels = $g | % { $_.config.Substring(0, 2) }
    $c = New-Chart "Лаб.3: среднее время кадра по конфигурациям" "мс" 1000 420
    Add-Series $c "мс" $labels ($g | % { [double]::Parse($_.avg_ms, $inv) }) "Column" $blue
    Save $c "lab3_ms"
    $c = New-Chart "Лаб.3: draw calls по конфигурациям" "draw calls" 1000 420
    Add-Series $c "draw calls" $labels ($g | % { $_.draw_calls }) "Column" $red
    Save $c "lab3_dc"
    $c = New-Chart "Лаб.3: треугольников в кадре (тыс.)" "тыс. треугольников" 1000 420
    Add-Series $c "triangles" $labels ($g | % { [double]$_.triangles / 1000 }) "Column" $green
    Save $c "lab3_tris"
}

# ---------------- Lab 4 ----------------
$a = Import-Csv "$root\Lab4_Pathfinding\Results\algorithms.csv"
$c = New-Chart "Лаб.4: среднее время поиска пути от размера карты" "мс (лог. шкала)" 1000 450
$c.ChartAreas[0].AxisY.IsLogarithmic = $true
foreach ($alg in "Dijkstra_naive", "AStar_naive", "Dijkstra_heap", "AStar_heap") {
    $rows = $a | ? { $_.algorithm -eq $alg }
    Add-Series $c $alg ($rows | % { "$($_.size)x$($_.size)" }) ($rows | % { [double]::Parse($_.avg_ms, $inv) }) "Line"
}
foreach ($s in $c.Series) { $s.MarkerStyle = "Circle"; $s.MarkerSize = 7 }
Save $c "lab4_time"
$c = New-Chart "Лаб.4: раскрытые узлы (Dijkstra vs A*)" "узлов"
foreach ($alg in "Dijkstra_heap", "AStar_heap") {
    $rows = $a | ? { $_.algorithm -eq $alg }
    Add-Series $c $alg ($rows | % { "$($_.size)" }) ($rows | % { $_.avg_expanded }) "Column"
}
Save $c "lab4_expanded"
$ag = Import-Csv "$root\Lab4_Pathfinding\Results\agents.csv"
$c = New-Chart "Лаб.4: поиск пути для N агентов, карта 256x256" "мс всего"
foreach ($v in "AStar_no_cache", "AStar_path_cache") {
    $rows = $ag | ? { $_.variant -eq $v }
    Add-Series $c $v ($rows | % { $_.agents }) ($rows | % { [double]::Parse($_.total_ms, $inv) }) "Column"
}
Save $c "lab4_agents"

# ---------------- Lab 5 ----------------
if (Test-Path "$root\Lab5_Memory\Results\summary.csv") {
    $tl = Import-Csv "$root\Lab5_Memory\Results\pool_timeline.csv"
    $c = New-Chart "Лаб.5: GC-аллокации по кадрам при массовом спавне" "КБ/кадр" 1000 420
    $c.ChartAreas[0].AxisX.Interval = 50
    foreach ($v in "instantiate_destroy", "object_pool") {
        $rows = $tl | ? { $_.variant -eq $v }
        Add-Series $c $v ($rows | % { $_.frame }) ($rows | % { [double]::Parse($_.gc_alloc_kb, $inv) }) "Line"
    }
    Save $c "lab5_pool_gc"
    $c = New-Chart "Лаб.5: время логики спавна по кадрам" "мс" 1000 420
    $c.ChartAreas[0].AxisX.Interval = 50
    foreach ($v in "instantiate_destroy", "object_pool") {
        $rows = $tl | ? { $_.variant -eq $v }
        Add-Series $c $v ($rows | % { $_.frame }) ($rows | % { [double]::Parse($_.frame_ms, $inv) }) "Line"
    }
    Save $c "lab5_pool_ms"
    $lk = Import-Csv "$root\Lab5_Memory\Results\leaks.csv"
    $c = New-Chart "Лаб.5: число текстур в памяти по циклам загрузки/выгрузки уровня" "Texture2D" 1000 420
    foreach ($v in "leaky", "fixed") { $rows = $lk | ? { $_.variant -eq $v }; Add-Series $c $v ($rows | % { $_.cycle }) ($rows | % { $_.textures }) "Line" }
    foreach ($s in $c.Series) { $s.MarkerStyle = "Circle"; $s.MarkerSize = 6 }
    Save $c "lab5_leak_tex"
    $c = New-Chart "Лаб.5: память графического драйвера по циклам" "МБ" 1000 420
    foreach ($v in "leaky", "fixed") { $rows = $lk | ? { $_.variant -eq $v }; Add-Series $c $v ($rows | % { $_.cycle }) ($rows | % { [double]::Parse($_.gfx_mb, $inv) }) "Line" }
    foreach ($s in $c.Series) { $s.MarkerStyle = "Circle"; $s.MarkerSize = 6 }
    Save $c "lab5_leak_gfx"
    $sm = Import-Csv "$root\Lab5_Memory\Results\summary.csv"
    $tc = $sm | ? { $_.experiment -eq "texture_compression" }
    $c = New-Chart "Лаб.5: память текстуры 2048x2048 в разных форматах" "МБ"
    Add-Series $c "МБ" ($tc | % { $_.variant }) ($tc | % { [double]::Parse($_.value, $inv) }) "Bar" $blue
    Save $c "lab5_tex_compression"
    $ac = $sm | ? { $_.experiment -eq "audio_compression" }
    $c = New-Chart "Лаб.5: память аудиоклипа 20 с, стерео 44.1 кГц" "МБ"
    Add-Series $c "МБ" ($ac | % { $_.variant }) ($ac | % { [double]::Parse($_.value, $inv) }) "Bar" $green
    Save $c "lab5_audio_compression"
}
