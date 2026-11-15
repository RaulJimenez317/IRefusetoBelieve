param([string]$Case = 'CemeterySeries')
$ErrorActionPreference = 'Stop'
$taskRoot = Split-Path $PSScriptRoot -Parent
$player = Join-Path $taskRoot 'Logs/OnlineBlock2/Player/IRTBOnline.exe'
$cases = @{
    CemeterySeries = @('fullGameProbe', 1, 2, 0)
    MansionSeries = @('fullGameProbe', 0, 1, 0)
    MansionTwoRound = @('fullGameProbe', 0, 1, 0)
    RandomSeries = @('fullGameProbe', 2, 2, 0)
    CemeteryParry = @('combatProbe', 1, 2, 0)
    CemeteryDodge = @('combatProbe', 1, 1, 1)
    CemeteryPistol = @('combatProbe', 1, 2, 2)
}
if (!$cases.ContainsKey($Case)) { throw 'Unknown test case' }
$spec = $cases[$Case]
$folder = Join-Path $taskRoot ('Logs/TwoMaps/' + $Case + '-' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Path $folder | Out-Null
$owned = @()
try {
    foreach ($peer in @('host', 'client')) {
        # The Client deliberately passes a different map choice: only the Host may configure it.
        $map = if ($peer -eq 'host') { $spec[1] } else { 0 }
        $arguments = @('-batchmode', '-nographics', "--$($spec[0])=$peer", "--probeFolder=$folder", "--map=$map", "--survivorSeat=$($spec[2])", "--probeProfile=$($spec[3])", '--netDelayMs=100', '-logFile', (Join-Path $folder "$peer-runtime.log"))
        if ($Case -eq 'MansionTwoRound') { $arguments += '--twoRoundWin=1' }
        $owned += Start-Process -FilePath $player -ArgumentList $arguments -WorkingDirectory $taskRoot -WindowStyle Hidden -PassThru
    }
    Write-Output "RUNNING $Case $folder"
    $deadline = (Get-Date).AddMinutes(15)
    while (@($owned | Where-Object { !$_.HasExited }).Count -gt 0) {
        if ((Get-Date) -gt $deadline) { throw "Timed out: $folder" }
        Start-Sleep -Seconds 3
        foreach ($process in $owned) { $process.Refresh() }
    }
    foreach ($peer in @('host', 'client')) {
        $report = Get-Content -LiteralPath (Join-Path $folder "$peer.txt")
        if (($report -match '^FAIL ').Count -gt 0 -or ($report -match '^TOTAL ').Count -eq 0) { throw "Failed $peer; inspect $folder" }
        Write-Output "$peer : $(($report -match '^PASS ').Count) checks; $($report -match '^TOTAL ')"
    }
    Write-Output "PASSED $Case"
}
finally {
    # Only processes created by this invocation are candidates for timeout cleanup.
    foreach ($process in $owned) { if (!$process.HasExited) { Stop-Process -Id $process.Id } }
}
