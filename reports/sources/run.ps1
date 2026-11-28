param([string]$Project, [string]$Method)
$U = "C:\Program Files\Unity\Hub\Editor\6000.4.6f1\Editor\Unity.exe"
$P = "C:\Users\Administrator\unity_labs_v2\$Project"
$log = "$P\run_$Method.log"
$proc = Start-Process -FilePath $U -ArgumentList "-batchmode","-projectPath",$P,"-executeMethod",$Method,"-logFile",$log -PassThru
if (-not $proc.WaitForExit(1500000)) { $proc.Kill(); "TIMEOUT" }
"exit=$($proc.ExitCode)"
Select-String -Path $log -Pattern "error CS|Exception:" | Where-Object { $_.Line -notmatch "BIOS|SearchDatabase|ArgumentOutOfRange" } | Select-Object -First 10 | ForEach-Object { $_.Line }
