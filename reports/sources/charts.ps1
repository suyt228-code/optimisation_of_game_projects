# Charts for the student-2 lab reports (blue/orange palette)
Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Windows.Forms.DataVisualization
$ErrorActionPreference = "Stop"
$root = "C:\Users\Administrator\unity_labs_v2"
$out = "$root\report\img"; New-Item -ItemType Directory -Force $out | Out-Null
$inv = [Globalization.CultureInfo]::InvariantCulture
$c1 = [Drawing.Color]::FromArgb(230, 126, 34); $c2 = [Drawing.Color]::FromArgb(41, 98, 168); $c3 = [Drawing.Color]::FromArgb(120, 120, 120)

function New-Chart([string]$title, [string]$yTitle, [int]$w = 980, [int]$h = 420) {
    $c = New-Object System.Windows.Forms.DataVisualization.Charting.Chart; $c.Width = $w; $c.Height = $h; $c.BackColor = [Drawing.Color]::White
    $a = New-Object System.Windows.Forms.DataVisualization.Charting.ChartArea; $a.AxisY.Title = $yTitle; $a.AxisX.Interval = 1
    $a.AxisX.MajorGrid.Enabled = $false; $a.AxisY.MajorGrid.LineColor = [Drawing.Color]::FromArgb(230, 230, 230)
    $a.AxisX.LabelStyle.Font = New-Object Drawing.Font("Calibri", 9); $c.ChartAreas.Add($a)
    $t = New-Object System.Windows.Forms.DataVisualization.Charting.Title; $t.Text = $title; $t.Font = New-Object Drawing.Font("Calibri", 13, [Drawing.FontStyle]::Bold); $c.Titles.Add($t)
    $c.Legends.Add((New-Object System.Windows.Forms.DataVisualization.Charting.Legend)); $c.Legends[0].Docking = "Bottom"
    return $c
}
function Add-S($chart, $name, $labels, $values, $color, $type = "Column") {
    $s = New-Object System.Windows.Forms.DataVisualization.Charting.Series; $s.Name = $name; $s.ChartType = $type; $s.Color = $color
    if ($type -eq "Column" -or $type -eq "Bar") { $s.IsValueShownAsLabel = $true; $s.LabelFormat = "0.##" } else { $s.BorderWidth = 2 }
    for ($i = 0; $i -lt $values.Count; $i++) { [void]$s.Points.AddXY([string]$labels[$i], [double]$values[$i]) }
    $chart.Series.Add($s)
}
function Save($c, $n) { $c.SaveImage("$out\$n.png", "Png"); "saved $n" }
function Num($s) { [double]::Parse($s, $inv) }
function Sum($p) { $h = @{}; Get-Content $p | % { $k, $v = $_ -split "=", 2; $h[$k] = Num $v }; $h }

# ---------- Lab 1 ----------
$n = Sum "$root\Lab1_ProfilerStudy\Results\naive_summary.txt"; $t = Sum "$root\Lab1_ProfilerStudy\Results\tuned_summary.txt"
$c = New-Chart "ЛР1: из чего состоит кадр (мс)" "мс"
$lab = "Кадр целиком", "Скрипты (BehaviourUpdate)", "Физика (PhysicsFixedUpdate)", "GC.Collect"
Add-S $c "Исходная версия" $lab @($n.avg_frame_ms, $n.ms_BehaviourUpdate, $n."ms_FixedUpdate.PhysicsFixedUpdate", $n."ms_GC.Collect") $c1
Add-S $c "Оптимизированная" $lab @($t.avg_frame_ms, $t.ms_BehaviourUpdate, $t."ms_FixedUpdate.PhysicsFixedUpdate", $t."ms_GC.Collect") $c2
Save $c "l1_breakdown"
$fn = Import-Csv "$root\Lab1_ProfilerStudy\Results\naive_frames.csv"; $ft = Import-Csv "$root\Lab1_ProfilerStudy\Results\tuned_frames.csv"
$c = New-Chart "ЛР1: время кадра по кадрам" "мс" 980 380; $c.ChartAreas[0].AxisX.Interval = 50
Add-S $c "Исходная версия" ($fn.frame) ($fn | % { Num $_.frame_ms }) $c1 "Line"; Add-S $c "Оптимизированная" ($ft.frame) ($ft | % { Num $_.frame_ms }) $c2 "Line"
Save $c "l1_timeline"
$c = New-Chart "ЛР1: память и рендеринг" "" 980 380
$lab = "GC, КБ/кадр", "SetPass calls / 10"
Add-S $c "Исходная версия" $lab @($n.gc_kb_per_frame, ($n.setpass / 10)) $c1; Add-S $c "Оптимизированная" $lab @($t.gc_kb_per_frame, ($t.setpass / 10)) $c2
Save $c "l1_gc_setpass"

# ---------- Lab 2 ----------
$e = Import-Csv "$root\Lab2_TowerDefense\Results\experiments.csv"
function E($x, $v, $m) { Num (($e | ? { $_.experiment -eq $x -and $_.variant -eq $v -and $_.metric -eq $m }).value) }
$c = New-Chart "ЛР2: самый длинный кадр — блокирующие операции и их асинхронные версии" "мс"
$lab = "Загрузка 8 аудиоклипов", "Расчёт тепловой карты 512×512"
Add-S $c "В основном потоке" $lab @((E loading blocking_Resources.Load longest_frame_ms), (E threading main_thread main_thread_block_ms)) $c1
Add-S $c "await / фоновый поток" $lab @((E loading await_Resources.LoadAsync longest_frame_ms), (E threading Awaitable.BackgroundThreadAsync longest_frame_ms)) $c2
Save $c "l2_async"
$c = New-Chart "ЛР2: кэширование, пул и Service Locator" "мс"
$lab = "Путь для 200 врагов, мс/кадр", "Спавн волны, мс/кадр", "1000 поисков сервиса, мс"
Add-S $c "Без паттерна" $lab @((E caching bfs_per_enemy ms_per_frame_200_enemies), (E pooling Instantiate_Destroy avg_ms_per_frame), (E lookup FindAnyObjectByType_x1000 ms)) $c1
Add-S $c "С паттерном" $lab @((E caching cached_flow_field ms_per_frame_200_enemies), (E pooling Factory_ObjectPool avg_ms_per_frame), (E lookup ServiceLocator_x1000 ms)) $c2
Save $c "l2_patterns"

# ---------- Lab 3 ----------
$g = Import-Csv "$root\Lab3_RenderOptimization\Results\render_configs.csv"; $g += Import-Csv "$root\Lab3_RenderOptimization\Results\render_baked.csv"
$lab = $g | % { $_.config.Split("_")[0] }
$c = New-Chart "ЛР3: время кадра по конфигурациям" "мс"; Add-S $c "Среднее время кадра" $lab ($g | % { Num $_.avg_ms }) $c2; Save $c "l3_ms"
$c = New-Chart "ЛР3: треугольники в кадре (млн) и видимые колонны (/100)" ""
Add-S $c "Треугольники, млн" $lab ($g | % { (Num $_.triangles) / 1e6 }) $c1; Add-S $c "Видимые колонны / 100" $lab ($g | % { (Num $_.visible_renderers) / 100 }) $c3
Save $c "l3_tris"
$c = New-Chart "ЛР3: SetPass calls и тени" ""
Add-S $c "SetPass calls" $lab ($g | % { Num $_.setpass }) $c2; Add-S $c "Shadow casters / 10" $lab ($g | % { (Num $_.shadow_casters) / 10 }) $c1
Save $c "l3_setpass"

# ---------- Lab 4 ----------
if (Test-Path "$root\Lab4_WeightedPathfinding\Results\algorithms.csv") {
    $a = Import-Csv "$root\Lab4_WeightedPathfinding\Results\algorithms.csv"
    $c = New-Chart "ЛР4: время поиска (оптимизированная реализация), лог. шкала" "мс" 980 440; $c.ChartAreas[0].AxisY.IsLogarithmic = $true
    $cols = @{ Dijkstra = $c1; AStar = $c2; WeightedAStar = [Drawing.Color]::FromArgb(39, 174, 96); GreedyBestFirst = [Drawing.Color]::FromArgb(142, 68, 173); BFS = $c3 }
    foreach ($al in "Dijkstra", "AStar", "WeightedAStar", "GreedyBestFirst", "BFS") {
        $rows = $a | ? { $_.algorithm -eq $al -and $_.impl -eq "optimised" }
        Add-S $c $al ($rows | % { "$($_.size)²" }) ($rows | % { Num $_.avg_ms }) $cols[$al] "Line"
    }
    foreach ($s in $c.Series) { $s.MarkerStyle = "Circle"; $s.MarkerSize = 7 }
    Save $c "l4_time"
    $rows = $a | ? { $_.size -eq "256" -and $_.impl -eq "optimised" -and $_.algorithm -ne "Prepare" }
    $c = New-Chart "ЛР4: карта 256×256 — раскрытые узлы и качество пути" ""
    Add-S $c "Раскрыто узлов / 1000" ($rows.algorithm) ($rows | % { (Num $_.avg_expanded) / 1000 }) $c2
    Add-S $c "Стоимость пути / оптимум" ($rows.algorithm) ($rows | % { Num $_.cost_vs_optimal }) $c1
    Save $c "l4_quality"
    $rows = $a | ? { $_.size -eq "128" -and $_.algorithm -ne "Prepare" }
    $c = New-Chart "ЛР4: карта 128×128 — базовая и оптимизированная реализация" "мс"
    Add-S $c "SortedSet + Dictionary" ($rows | ? impl -eq "baseline" | % algorithm) ($rows | ? impl -eq "baseline" | % { Num $_.avg_ms }) $c1
    Add-S $c "Бинарная куча + массивы" ($rows | ? impl -eq "optimised" | % algorithm) ($rows | ? impl -eq "optimised" | % { Num $_.avg_ms }) $c2
    Save $c "l4_impl"
    $cr = Import-Csv "$root\Lab4_WeightedPathfinding\Results\crowd.csv"
    $c = New-Chart "ЛР4: N юнитов к одной точке сбора (карта 256×256)" "мс"
    Add-S $c "A* для каждого юнита" ($cr | ? method -eq "AStar_per_unit" | % units) ($cr | ? method -eq "AStar_per_unit" | % { Num $_.total_ms }) $c1
    Add-S $c "Общее поле потока" ($cr | ? method -eq "FlowField_shared" | % units) ($cr | ? method -eq "FlowField_shared" | % { Num $_.total_ms }) $c2
    Save $c "l4_crowd"
}

# ---------- Lab 5 ----------
if (Test-Path "$root\Lab5_MemoryPools\Results\summary.csv") {
    $s5 = Import-Csv "$root\Lab5_MemoryPools\Results\summary.csv"
    function S5($x, $v, $m) { Num (($s5 | ? { $_.experiment -eq $x -and $_.variant -eq $v -and $_.metric -eq $m }).value) }
    $tl = Import-Csv "$root\Lab5_MemoryPools\Results\spawning_timeline.csv"
    $c = New-Chart "ЛР5: объекты, хранящиеся в пуле (после всплеска на кадрах 50–110)" "объектов" 980 400; $c.ChartAreas[0].AxisX.Interval = 50
    foreach ($v in @(@{ n = "UnityEngine.Pool.ObjectPool"; c = $c1 }, @{ n = "ShrinkingPool"; c = $c2 })) {
        $rows = $tl | ? variant -eq $v.n; Add-S $c $v.n ($rows.frame) ($rows | % { Num $_.pooled_objects }) $v.c "Line"
    }
    Save $c "l5_pool_size"
    $c = New-Chart "ЛР5: три способа спавна снарядов" ""
    $vs = "Instantiate_Destroy", "UnityEngine.Pool.ObjectPool", "ShrinkingPool"
    Add-S $c "GC, КБ/кадр" $vs ($vs | % { S5 spawning $_ gc_kb_per_frame }) $c1
    Add-S $c "Логика, мс/кадр" $vs ($vs | % { S5 spawning $_ avg_logic_ms }) $c2
    Save $c "l5_spawning"
    $lk = Import-Csv "$root\Lab5_MemoryPools\Results\leaks.csv"
    $c = New-Chart "ЛР5: память графики по посещениям уровней" "МБ" 980 400
    Add-S $c "С утечками" ($lk | ? variant -eq naive | % visit) ($lk | ? variant -eq naive | % { Num $_.gfx_mb }) $c1 "Line"
    Add-S $c "После исправления" ($lk | ? variant -eq fixed | % visit) ($lk | ? variant -eq fixed | % { Num $_.gfx_mb }) $c2 "Line"
    foreach ($s in $c.Series) { $s.MarkerStyle = "Circle"; $s.MarkerSize = 6 }
    Save $c "l5_leaks"
    $tf = $s5 | ? experiment -eq "texture_format"
    $c = New-Chart "ЛР5: память текстуры 2048×2048 (с mip-картами)" "МБ"; Add-S $c "МБ" ($tf | % { $_.variant }) ($tf | % { Num $_.value }) $c2 "Bar"; Save $c "l5_textures"
    $af = $s5 | ? experiment -eq "audio_format"
    $c = New-Chart "ЛР5: память звука 15 с" "МБ"; Add-S $c "МБ" ($af | % { $_.variant }) ($af | % { Num $_.value }) $c1 "Bar"; Save $c "l5_audio"
}
