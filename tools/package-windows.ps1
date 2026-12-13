[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $PackageName,
    [Parameter(Mandatory)] [ValidateSet('standalone', 'lite')] [string] $Flavor
)
$ErrorActionPreference = 'Stop'
$directory = "publish/$Flavor"
$zipPath = "publish/$PackageName.zip"
$exe = "$directory/LuluPet.exe"
$required = @(
    'LuluPet.exe', 'LuluPet.Composition.dll', 'settings.json', 'release-metadata.json',
    'Assets/icons/app.ico', 'Assets/ui/bubble_default.png', 'Assets/dialogues/lines.json'
)
$poses = @('idle', 'walk', 'sleep', 'happy', 'eat', 'drag', 'angry', 'surprised', 'blink', 'chew')
$required += $poses | ForEach-Object { "Assets/pet/$_.png", "Assets/pet/lumei/$_.png" }

if ((Get-Item $exe).Length -lt 1MB) { throw "$exe is suspiciously small" }
Get-FileHash $exe -Algorithm SHA256 | Out-File "$exe.sha256.txt" -Encoding utf8
[ordered]@{
    schemaVersion = 1
    tag = if ($env:GITHUB_REF_TYPE -eq 'tag') { $env:GITHUB_REF_NAME } else { $null }
    commit = $env:GITHUB_SHA
    builtAtUtc = (Get-Date).ToUniversalTime().ToString('o')
    runtimeIdentifier = 'win-x64'
    selfContained = $Flavor -eq 'standalone'
} | ConvertTo-Json | Set-Content "$directory/release-metadata.json" -Encoding utf8

foreach ($entry in $required) {
    if ((Get-Item (Join-Path $directory $entry)).Length -le 0) { throw "Empty file $entry" }
}
$assetBytes = (Get-ChildItem "$directory/Assets" -Recurse -File | Measure-Object Length -Sum).Sum
$installedBytes = (Get-ChildItem $directory -Recurse -File | Measure-Object Length -Sum).Sum
if ($assetBytes -gt 5010513) { throw "Asset size exceeds 10% of the 1a9fce8 baseline." }
if ($Flavor -eq 'lite' -and $installedBytes -gt 5010513) {
    throw "Lite files exceed 10% of the original assets alone. Check for bundled runtimes or duplicate content."
}

Compress-Archive -Path "$directory/*" -DestinationPath $zipPath -CompressionLevel Optimal -Force
$zip = [System.IO.Compression.ZipFile]::OpenRead($zipPath)
try {
    $names = @($zip.Entries | ForEach-Object { $_.FullName.Replace('\','/') })
    foreach ($entry in $required) {
        if ($entry -notin $names) { throw "$entry missing from $zipPath" }
    }
    if (($names | Where-Object { $_ -like 'Assets/pet/*.png' }).Count -ne (2 * $poses.Count)) {
        throw "Wrong animation asset count in $zipPath"
    }
} finally {
    $zip.Dispose()
}
$archiveBytes = (Get-Item $zipPath).Length
if ($archiveBytes -lt 1MB) { throw "$zipPath is suspiciously small" }
Get-FileHash $zipPath -Algorithm SHA256 | Out-File "$zipPath.sha256.txt" -Encoding utf8
$report = "$Flavor | $assetBytes | $installedBytes | $archiveBytes"
Write-Host $report
if ($env:GITHUB_STEP_SUMMARY) { Add-Content $env:GITHUB_STEP_SUMMARY $report }
