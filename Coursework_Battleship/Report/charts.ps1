# Coursework charts (before vs after) from Benchmarks/comparison_*.csv, build reports and frame logs.
Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Windows.Forms.DataVisualization
$ErrorActionPreference = "Stop"
$P = Split-Path $PSScriptRoot -Parent
$out = Join-Path $PSScriptRoot "img"
New-Item -ItemType Directory -Force $out | Out-Null
$inv = [Globalization.CultureInfo]::InvariantCulture
$cB = [Drawing.Color]::FromArgb(200, 80, 70); $cA = [Drawing.Color]::FromArgb(60, 150, 90)

function New-Chart([string]$title, [string]$yTitle, [int]$w = 1000, [int]$h = 430) {
    $c = New-Object System.Windows.Forms.DataVisualization.Charting.Chart
    $c.Width = $w; $c.Height = $h; $c.BackColor = [Drawing.Color]::White
    $a = New-Object System.Windows.Forms.DataVisualization.Charting.ChartArea
    $a.AxisY.Title = $yTitle; $a.AxisX.Interval = 1; $a.AxisX.MajorGrid.Enabled = $false
    $a.AxisY.MajorGrid.LineColor = [Drawing.Color]::Gainsboro
    $a.AxisX.LabelStyle.Font = New-Object Drawing.Font("Segoe UI", 9)
    $c.ChartAreas.Add($a)
    $t = New-Object System.Windows.Forms.DataVisualization.Charting.Title; $t.Text = $title; $t.Font = New-Object Drawing.Font("Segoe UI", 12, [Drawing.FontStyle]::Bold)
    $c.Titles.Add($t)
    $c.Legends.Add((New-Object System.Windows.Forms.DataVisualization.Charting.Legend))
    return $c
}
function Add-Series($chart, [string]$name, $labels, $values, $color, [string]$type = "Column") {
    $s = New-Object System.Windows.Forms.DataVisualization.Charting.Series
    $s.Name = $name; $s.ChartType = $type; $s.Color = $color
    if ($type -eq "Column") { $s.IsValueShownAsLabel = $true; $s.LabelFormat = "0.##" } else { $s.BorderWidth = 2 }
    for ($i = 0; $i -lt $values.Count; $i++) { [void]$s.Points.AddXY([string]$labels[$i], [double]$values[$i]) }
    $chart.Series.Add($s)
}
function Save($chart, $name) { $chart.SaveImage("$out\$name.png", "Png"); "saved $name" }

$rel = Import-Csv "$P\Benchmarks\comparison_release.csv"
$dev = Import-Csv "$P\Benchmarks\comparison_development.csv"
function Pick($rows, $seg, $met, $col) { [double]::Parse((($rows | ? { $_.segment -eq $seg -and $_.metric -eq $met }).$col), $inv) }
$segs = "MainMenu_idle", "ShipsAssigment_idle", "ShipsAssigment_place_fleet", "BotGame_idle", "BotGame_match", "Tutorial_steps", "Statistic_idle", "Settings_idle"
$lbl = "Меню", "Расстановка", "Расст.: клики", "Бой: ожидание", "Бой с ботом", "Обучение", "Статистика", "Настройки"

function Grouped($rows, $met, $title, $ytitle, $name, $scale = 1.0) {
    $c = New-Chart $title $ytitle
    Add-Series $c "До" $lbl ($segs | % { (Pick $rows $_ $met "before") * $scale }) $cB
    Add-Series $c "После" $lbl ($segs | % { (Pick $rows $_ $met "after") * $scale }) $cA
    Save $c $name
}
Grouped $rel "avg_frame_ms" "Среднее время кадра (релизная сборка, среднее 3 прогонов)" "мс" "cw_frame_avg"
Grouped $rel "p95_frame_ms" "95-й перцентиль времени кадра (релизная сборка)" "мс" "cw_frame_p95"
Grouped $dev "marker_BehaviourUpdate_avg_ms" "Время скриптов Update (BehaviourUpdate), dev-сборка" "мс/кадр" "cw_scripts"
Grouped $dev "gc_alloc_bytes_per_frame" "GC-аллокации за кадр (dev-сборка; ~0,4 КБ — запись CSV самим стендом)" "КБ/кадр" "cw_gc" 0.0009765625
Grouped $dev "texture_memory_mb" "Память текстур и render targets (dev-сборка)" "МБ" "cw_texmem"
Grouped $dev "setpass_avg" "SetPass calls (dev-сборка)" "вызовов/кадр" "cw_setpass"

$ls = "load_ShipsAssigment", "load_BotGame", "load_Tutorial", "load_Statistic", "load_Settings", "load_MainMenu"
$c = New-Chart "Время загрузки сцен (релизная сборка)" "мс"
Add-Series $c "До" ($ls | % { $_.Replace("load_", "") }) ($ls | % { Pick $rel $_ "load_ms" "before" }) $cB
Add-Series $c "После" ($ls | % { $_.Replace("load_", "") }) ($ls | % { Pick $rel $_ "load_ms" "after" }) $cA
Save $c "cw_load"

# ---- summary chart: startup, build size, memory
function Rep($label, $key) { $l = (Get-Content "$P\Builds\$label\Release\build_report.txt" | ? { $_ -like "$key=*" }); [double]::Parse($l.Split("=")[1], $inv) }
$c = New-Chart "Сборка, запуск и память: до и после" "" 1000 430
$cats = "Размер билда, МБ", "Папка Data, МБ", "Старт до 1-го кадра, с", "Пик памяти процесса, ×10 МБ", "Память текстур, МБ"
$bv = @((Rep before total_size_mb), (Rep before data_folder_mb), ((Pick $rel startup time_to_first_frame_ms before) / 1000), ((Pick $rel memory peak_system_used_mb before) / 10), (Pick $dev memory peak_texture_mb before))
$av = @((Rep after total_size_mb), (Rep after data_folder_mb), ((Pick $rel startup time_to_first_frame_ms after) / 1000), ((Pick $rel memory peak_system_used_mb after) / 10), (Pick $dev memory peak_texture_mb after))
Add-Series $c "До" $cats $bv $cB
Add-Series $c "После" $cats $av $cA
Save $c "cw_summary"

# ---- GC timeline in the bot match (dev run 1)
$c = New-Chart "GC-аллокации по кадрам: бой с ботом (dev-сборка, прогон 1)" "байт/кадр" 1000 400
$c.ChartAreas[0].AxisX.Interval = 100
foreach ($s in @(@{ n = "До"; f = "before_development"; c = $cB }, @{ n = "После"; f = "after_development"; c = $cA })) {
    $rows = Import-Csv "$P\Benchmarks\$($s.f)\run1_frames.csv" | ? { $_.segment -eq "BotGame_match" }
    Add-Series $c $s.n ($rows | % { $_.frame }) ($rows | % { $_.gc_bytes }) $s.c "Line"
}
Save $c "cw_gc_timeline"

# ---- build composition
function Typ($label, $t) { $l = (Get-Content "$P\Builds\$label\Release\build_report.txt" | ? { $_ -like "$t=*" }); if ($l) { [double]::Parse($l.Split("=")[1], $inv) } else { 0 } }
function DirMB($path) { (Get-ChildItem $path -Recurse -File | Measure-Object Length -Sum).Sum / 1MB }
$c = New-Chart "Состав сборки (Release)" "МБ"
$cats = "Текстуры", "Шейдеры", "Managed DLL", "Прочие данные"
$b = @((Typ before Texture2D), (Typ before Shader), (DirMB "$P\Builds\before\Release\Battleship_Data\Managed")); $b += (Rep before data_folder_mb) - ($b | Measure-Object -Sum).Sum
$a = @((Typ after Texture2D), (Typ after Shader), (DirMB "$P\Builds\after\Release\Battleship_Data\Managed")); $a += (Rep after data_folder_mb) - ($a | Measure-Object -Sum).Sum
Add-Series $c "До" $cats $b $cB
Add-Series $c "После" $cats $a $cA
Save $c "cw_build_composition"

# ---- frame-time timeline over the whole route (release run 1): equivalent of the Profiler CPU graph
$c = New-Chart "Время кадра по всему маршруту (релизная сборка, прогон 1)" "мс" 1100 420
$c.ChartAreas[0].AxisX.Interval = 500
$c.ChartAreas[0].AxisY.Maximum = 120
foreach ($s in @(@{ n = "До"; f = "before_release"; c = $cB }, @{ n = "После"; f = "after_release"; c = $cA })) {
    $rows = Import-Csv "$P\Benchmarks\$($s.f)\run1_frames.csv"
    $idx = 0; $labels = @(); $vals = @()
    foreach ($r in $rows) { $labels += $idx; $vals += [double]::Parse($r.ms, $inv); $idx++ }
    Add-Series $c $s.n $labels $vals $s.c "Line"
}
foreach ($s in $c.Series) { $s.BorderWidth = 1 }
Save $c "cw_frame_timeline"
