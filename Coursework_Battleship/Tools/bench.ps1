# Runs the automated benchmark route N times on a build and stores CSVs in Benchmarks/<Build>_<kind><Suffix>/.
# usage: Tools\bench.ps1 -Build before -Kind Release -Runs 3
#        Tools\bench.ps1 -Build before -Kind Development -Runs 1 -Extra "-capture" -Suffix "_capture"
param([string]$Build, [string]$Kind = "Release", [int]$Runs = 3, [string]$Extra = "", [string]$Suffix = "")
$P = Split-Path $PSScriptRoot -Parent
$exe = Join-Path $P "Builds\$Build\$Kind\Battleship.exe"
$out = Join-Path $P ("Benchmarks\" + $Build + "_" + $Kind.ToLower() + $Suffix)
New-Item -ItemType Directory -Force $out | Out-Null
for ($i = 1; $i -le $Runs; $i++) {
    $label = "run$i"
    $log = Join-Path $out "$label.player.log"
    $argList = @("-benchmark", "`"$out`"", "-label", $label, "-screen-fullscreen", "0", "-screen-width", "1920", "-screen-height", "1080", "-logFile", "`"$log`"")
    if ($Extra) { $argList += $Extra }
    $sw = [Diagnostics.Stopwatch]::StartNew()
    $proc = Start-Process -FilePath $exe -ArgumentList $argList -PassThru
    if (-not $proc.WaitForExit(900000)) { $proc.Kill(); "run $i TIMEOUT"; continue }
    $sw.Stop()
    "run $i exit=$($proc.ExitCode) wall=$([math]::Round($sw.Elapsed.TotalSeconds,1))s summary=" + (Test-Path (Join-Path $out "$label`_summary.csv"))
}
