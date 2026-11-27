# Averages run*_summary.csv files of each Benchmarks/<set> folder into Benchmarks/<set>/mean.csv
# and builds Benchmarks/comparison_<kind>.csv (before vs after, change in %).
param([string[]]$Sets = @("before_release", "before_development", "after_release", "after_development"))
$P = Split-Path $PSScriptRoot -Parent
$inv = [Globalization.CultureInfo]::InvariantCulture
$means = @{}
foreach ($s in $Sets) {
    $dir = Join-Path $P "Benchmarks\$s"
    $files = Get-ChildItem $dir -Filter "run*_summary.csv" -ErrorAction SilentlyContinue
    if (-not $files) { continue }
    $acc = [ordered]@{}; $vals = @{}
    foreach ($f in $files) {
        foreach ($row in (Import-Csv $f.FullName)) {
            $k = "$($row.segment)|$($row.metric)"
            if (-not $acc.Contains($k)) { $acc[$k] = 0.0; $vals[$k] = New-Object System.Collections.Generic.List[double] }
            $v = [double]::Parse($row.value, $inv); $acc[$k] += $v; $vals[$k].Add($v)
        }
    }
    $lines = @("segment,metric,mean,min,max,runs")
    $m = @{}
    foreach ($k in $acc.Keys) {
        $n = $vals[$k].Count; $mean = $acc[$k] / $n
        $seg, $met = $k.Split("|")
        $lines += ("{0},{1},{2},{3},{4},{5}" -f $seg, $met, $mean.ToString("F3", $inv), ($vals[$k] | Measure-Object -Minimum).Minimum.ToString("F3", $inv), ($vals[$k] | Measure-Object -Maximum).Maximum.ToString("F3", $inv), $n)
        $m[$k] = $mean
    }
    Set-Content -Path (Join-Path $dir "mean.csv") -Value $lines -Encoding UTF8
    $means[$s] = $m
    "$s : $($files.Count) runs, $($acc.Count) metrics"
}
foreach ($kind in "release", "development") {
    $b = $means["before_$kind"]; $a = $means["after_$kind"]
    if (-not $b -or -not $a) { continue }
    $lines = @("segment,metric,before,after,change_pct")
    foreach ($k in $b.Keys | Sort-Object) {
        if (-not $a.ContainsKey($k)) { continue }
        $seg, $met = $k.Split("|")
        $chg = if ($b[$k] -ne 0) { (($a[$k] - $b[$k]) / [math]::Abs($b[$k]) * 100).ToString("F1", $inv) } else { "" }
        $lines += "$seg,$met,$($b[$k].ToString('F3', $inv)),$($a[$k].ToString('F3', $inv)),$chg"
    }
    Set-Content -Path (Join-Path $P "Benchmarks\comparison_$kind.csv") -Value $lines -Encoding UTF8
    "comparison_$kind.csv written"
}
