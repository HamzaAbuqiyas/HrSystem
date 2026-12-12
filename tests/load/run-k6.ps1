# Runs a k6 scenario in Docker with the LIVE web dashboard (http://localhost:5665) and saves:
#   results/<Name>.html (the graphs, to open later) and results/<Name>.txt (the summary).
#   .\run-k6.ps1 -Script morning-rush.js -Name rush -Env @{ PEAK = '20' }
param([string]$Script, [string]$Name, [hashtable]$Env = @{})
$here = $PSScriptRoot
$envArgs = $Env.GetEnumerator() | ForEach-Object { '-e'; "$($_.Key)=$($_.Value)" }
$host.UI.RawUI.WindowTitle = "LIVE: k6 $Name"
$log = "$here\results\$Name.txt"
Remove-Item $log, "$here\results\$Name.done" -ErrorAction SilentlyContinue

# Each output line goes to the screen AND (as UTF-8) to the log. (Tee-Object would write UTF-16 in Windows PowerShell.)
docker run --rm -i -p 5665:5665 -v "${here}:/scripts" `
  -e K6_WEB_DASHBOARD=true -e K6_WEB_DASHBOARD_HOST=0.0.0.0 -e K6_WEB_DASHBOARD_PERIOD=2s `
  -e "K6_WEB_DASHBOARD_EXPORT=/scripts/results/$Name.html" `
  -e "NAME=$Name" grafana/k6 run @envArgs "/scripts/$Script" 2>&1 | ForEach-Object {
    $line = "$_"
    $line
    Add-Content -Path $log -Value $line -Encoding utf8
  }
"--- finished: results\$Name.html ---" | Out-File -Encoding utf8 "$here\results\$Name.done"
