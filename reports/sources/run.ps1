param([string]$Project, [string]$Method)
$U = "C:\Program Files\Unity\Hub\Editor\6000.6.11f1\Editor\Unity.exe"
$P = "C:\Users\Administrator\unity_labs\$Project"
$log = "$P\run_$Method.log"
$proc = Start-Process -FilePath $U -ArgumentList "-batchmode","-projectPath",$P,"-executeMethod",$Method,"-logFile",$log -Wait -PassThru
"exit=$($proc.ExitCode)"
Select-String -Path $log -Pattern "error CS|Exception:" | Where-Object { $_.Line -notmatch "BIOS" } | Select-Object -First 10 | ForEach-Object { $_.Line }
