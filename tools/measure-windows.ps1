[CmdletBinding(DefaultParameterSetName='Process')]
param(
    [Parameter(Mandatory, ParameterSetName='Process')] [int] $ProcessId,
    [Parameter(Mandatory, ParameterSetName='CI')] [switch] $CompareBuilds,
    [ValidateRange(5, 120)] [int] $Seconds = 20
)
$ErrorActionPreference = 'Stop'

function Measure-PetProcess([System.Diagnostics.Process] $Process, [string] $Name) {
    $Process.Refresh()
    if ($Process.HasExited) { throw "$Name exited before sampling" }
    $window = $Process.MainWindowTitle
    $renderer = if ($Name -eq 'baseline') {
        'WPF-frames'
    } elseif ($window -match '^LuluPet \[(.+)\]$') {
        $Matches[1]
    } else {
        'unknown'
    }
    if ($Name -ne 'running' -and $renderer -eq 'unknown') { throw "$Name has no active pet renderer" }
    $cpu = $Process.TotalProcessorTime
    $timer = [Diagnostics.Stopwatch]::StartNew()
    $private = [Collections.Generic.List[long]]::new()
    $workingSet = [Collections.Generic.List[long]]::new()
    do {
        Start-Sleep -Milliseconds 500
        $Process.Refresh()
        if ($Process.HasExited) { throw "$Name exited while sampling" }
        $private.Add($Process.PrivateMemorySize64)
        $workingSet.Add($Process.WorkingSet64)
    } while ($timer.Elapsed.TotalSeconds -lt $Seconds)
    $cpuMs = ($Process.TotalProcessorTime - $cpu).TotalMilliseconds
    $timer.Stop()
    if ($Process.MainWindowTitle -ne $window) { throw "$Name switched renderers during sampling" }
    $middle = [int][Math]::Floor($private.Count / 2)
    $private.Sort()
    $workingSet.Sort()
    [pscustomobject]@{
        name = $Name
        renderer = $renderer
        seconds = [Math]::Round($timer.Elapsed.TotalSeconds, 3)
        samples = $workingSet.Count
        cpuMilliseconds = $cpuMs
        cpuPercentOfOneCore = [Math]::Round(100 * $cpuMs / $timer.Elapsed.TotalMilliseconds, 4)
        medianPrivateBytes = $private[$middle]
        medianWorkingSetBytes = $workingSet[$middle]
        peakWorkingSetBytes = $Process.PeakWorkingSet64
    }
}

if ($PSCmdlet.ParameterSetName -eq 'Process') {
    # Read-only sampling of a running process. No clipboard, registry or user file access.
    Measure-PetProcess (Get-Process -Id $ProcessId) 'running' | ConvertTo-Json
    return
}

# Only the disposable hosted runner should launch the old build, which reads the Windows
# clipboard and applies the startup registry preference when its main window loads.
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:LULUPET_RUNNER -ne 'github-hosted') {
    throw 'Use -ProcessId for local measurements. Build comparison launches apps on a clean hosted runner.'
}

$env:LULUPET_DIAGNOSTICS = '1'
$results = foreach ($name in @('baseline', 'standalone', 'lite')) {
    $folder = (Resolve-Path "publish/$name").Path
    $exe = Join-Path $folder 'LuluPet.exe'
    $installed = (Get-ChildItem $folder -File -Recurse | Measure-Object Length -Sum).Sum
    $process = Start-Process -FilePath $exe -WorkingDirectory $folder -PassThru
    try {
        if (!$process.WaitForInputIdle(30000)) { throw "$name did not reach input idle" }
        Start-Sleep -Seconds 4
        $sample = Measure-PetProcess $process $name
        $sample | Add-Member -NotePropertyName installedBytes -NotePropertyValue $installed
        $sample
    } finally {
        if (!$process.HasExited) {
            $process.Kill()
            $process.WaitForExit()
        }
        $process.Dispose()
    }
}

$results | ConvertTo-Json | Set-Content 'publish/idle-metrics.json' -Encoding utf8
$results | Format-Table
$summary = @('### Idle measurements', '',
    'Same Windows runner, 4 s warm-up. CPU is relative to a single core. Memory values are in bytes.',
    '', 'Metric | Baseline | Standalone | Lite | Standalone / baseline | Lite / baseline',
    '--- | ---: | ---: | ---: | ---: | ---:',
    "Renderer | $($results[0].renderer) | $($results[1].renderer) | $($results[2].renderer) | |")
foreach ($metric in @('cpuPercentOfOneCore', 'medianPrivateBytes', 'medianWorkingSetBytes', 'peakWorkingSetBytes', 'installedBytes')) {
    $base = $results[0].$metric
    $full = $results[1].$metric
    $lite = $results[2].$metric
    $fullPercent = if ($base -gt 0) { '{0:P2}' -f ($full / $base) } else { 'n/a' }
    $litePercent = if ($base -gt 0) { '{0:P2}' -f ($lite / $base) } else { 'n/a' }
    $summary += "$metric | $base | $full | $lite | $fullPercent | $litePercent"
}
$summary | Add-Content $env:GITHUB_STEP_SUMMARY
