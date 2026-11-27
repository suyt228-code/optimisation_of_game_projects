# Runs Unity 6000.4.6f1 in batch mode on this project.
# usage: Tools\unity.ps1 -Method CourseworkBuild.Release -Label before
param([string]$Method, [string]$Label = "current", [string]$Log = "")
$U = "C:\Program Files\Unity\Hub\Editor\6000.4.6f1\Editor\Unity.exe"
$P = Split-Path $PSScriptRoot -Parent
if (-not $Log) { $Log = Join-Path $P "Logs\batch_$($Method)_$Label.log" }
New-Item -ItemType Directory -Force (Split-Path $Log) | Out-Null
$args = @("-batchmode", "-quit", "-projectPath", $P, "-logFile", $Log, "-buildLabel", $Label)
if ($Method) { $args += @("-executeMethod", $Method) }
$proc = Start-Process -FilePath $U -ArgumentList $args -Wait -PassThru
"exit=$($proc.ExitCode)  log=$Log"
Select-String -Path $Log -Pattern "error CS|COURSEWORK BUILD|Build Finished|Error building" | Select-Object -First 15 | ForEach-Object { $_.Line }
