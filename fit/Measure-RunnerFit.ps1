#requires -Version 7.0
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Inputs,
    [Parameter(Mandatory)][string]$Identity,
    [Parameter(Mandatory)][string]$Output,
    [Parameter(Mandatory)][ValidateRange(1,2147483647)][long]$HelperMemoryBudgetBytes,
    [Parameter(Mandatory)][ValidateRange(1,2147483647)][long]$HelperDeadlineMilliseconds,
    [string]$FixtureReceiptZip,
    [string]$OfflineArchives,
    [string]$OfflineScratch
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$offline = [bool]$OfflineArchives
$receipt = $null
if (!$offline) {
    if (!$FixtureReceiptZip) { throw 'Supply the downloaded single-file transport fixture ZIP' }
    $receipt = Get-Item -LiteralPath $FixtureReceiptZip
    $zip = [IO.Compression.ZipFile]::OpenRead($receipt.FullName)
    try {
        if ($zip.Entries.Count -ne 1 -or $zip.Entries[0].FullName -cne 'results.xml') {
            throw 'Unexpected transport fixture'
        }
        $receiptXmlBytes = $zip.Entries[0].Length
        if ($receiptXmlBytes -le 0) { throw 'Empty transport fixture' }
    } finally { $zip.Dispose() }
}
if (!$offline -and (!$IsWindows -or $env:RUNNER_ENVIRONMENT -cne 'github-hosted' -or
    $env:GITHUB_ACTIONS -cne 'true' -or $env:RUNNER_OS -cne 'Windows' -or
    $env:GITHUB_RUN_ATTEMPT -cne '1' -or $env:GITHUB_REPOSITORY -cne 'KhalidWorks/sandspire' -or
    !$env:ImageVersion -or !$env:FIT_JOB_ID -or $env:FIT_RUNNER_LABEL -cne 'windows-2022')) {
    throw 'Require the reviewed GitHub-hosted Windows Server 2022 job and provider job identity'
}
if ($offline -and !$OfflineScratch) { throw 'Specify scratch for the offline rehearsal' }

$fit = Get-Content -LiteralPath $Identity -Raw | ConvertFrom-Json -AsHashtable
$workflow = Join-Path $Inputs 'unity-editmode.yml'
$blob = '4f2a50dfa1a891724f2ad8feaa12253845ef0ac8'
$sha = '3ca6cc592cc58d37ec2f9fbf64010a40ff8433aa4ef2a3e003a359bf3f565d2a'
if ($fit.workflow_blob -cne $blob -or $fit.workflow_sha256 -cne $sha -or
    (Get-FileHash -LiteralPath $workflow).Hash.ToLowerInvariant() -cne $sha -or
    $fit.packages.Count -ne 3 -or !$fit.runner_artifacts -or !$fit.runner_licensing_profile) {
    throw 'Workflow, package or runner identity differs'
}
# Load the installed payload itself, with both workflow and decoded helper pins.
$helper = $null
foreach ($block in [regex]::Matches([IO.File]::ReadAllText($workflow), '(?:^ +[A-Za-z0-9+/=]+\r?\n)+', 'Multiline')) {
    $source = $null
    $unzip = $null
    try {
        $source = [IO.MemoryStream]::new([Convert]::FromBase64String($block.Value))
        $unzip = [IO.Compression.GZipStream]::new($source, [IO.Compression.CompressionMode]::Decompress)
        $decoded = [IO.MemoryStream]::new()
        $unzip.CopyTo($decoded)
        $bytes = $decoded.ToArray()
        if ([Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes)).ToLowerInvariant() -ceq
            '097e7d08361c3c9e661174a2cb6f112e4a4efe6ca507d6324f0fda7001bf1210') {
            $helper = [Text.Encoding]::UTF8.GetString($bytes)
            break
        }
    } catch [System.IO.InvalidDataException] {} catch [System.FormatException] {}
    finally {
        if ($unzip) { $unzip.Dispose() }
        if ($source) { $source.Dispose() }
    }
}
if (!$helper) { throw 'Embedded helper pin differs' }
. ([scriptblock]::Create($helper))

function Expand-Fixture([byte[]]$Raw, [string]$Destination) {
    $stream = [IO.MemoryStream]::new($Raw)
    $gzip = [IO.Compression.GZipStream]::new($stream, [IO.Compression.CompressionMode]::Decompress)
    $tar = [System.Formats.Tar.TarReader]::new($gzip)
    try {
        while ($entry = $tar.GetNextEntry()) {
            if ($entry.EntryType -eq 'Directory') { continue }
            $relative = $entry.Name.Substring(8)
            if ($relative -cin '.signature', '.attestation.p7m') { continue }
            $file = Join-Path $Destination $relative
            [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($file))
            if ($relative -ceq 'package.json') {
                $manifest = [Text.Encoding]::UTF8.GetString((Read-ArchiveManifest $entry.DataStream)) |
                    ConvertFrom-Json -AsHashtable
                $manifest['_fingerprint'] = [Convert]::ToHexString(
                    [Security.Cryptography.SHA1]::HashData($Raw)).ToLowerInvariant()
                [IO.File]::WriteAllText($file, (ConvertTo-UnityManifestValue $manifest 0) + "`n")
            } else {
                $writer = [IO.File]::Open($file, 'CreateNew')
                try { if ($entry.DataStream) { $entry.DataStream.CopyTo($writer) } }
                finally { $writer.Dispose() }
            }
        }
    } finally { $tar.Dispose(); $gzip.Dispose(); $stream.Dispose() }
}

# The pinned lock file is the reviewed pre-transition base; the three request maps are supplied
# with the identity manifest, exported from unity_localization_admission.additions().
$locked = @{dependencies=$fit.lock_entries}
$expectedNames = @('com.unity.addressables', 'com.unity.localization', 'com.unity.scriptablebuildpipeline')
if (($fit.packages.name -join ',') -cne ($expectedNames -join ',')) { throw 'Unexpected archive order' }
$rootName = "unity-$([Guid]::NewGuid().ToString('N').Substring(0,12))"
$parent = if ($offline) { $OfflineScratch } else { "$env:SystemDrive\" }
$root = Join-Path $parent $rootName
$cache = Join-Path $root 'project/Library/PackageCache'
$builtIn = Join-Path $root 'fixture-builtin'
[void][IO.Directory]::CreateDirectory($builtIn)
[void][IO.Directory]::CreateDirectory($cache)
$vol = [IO.DriveInfo]::new([IO.Path]::GetPathRoot([IO.Path]::GetFullPath($root)))
$startFree = $vol.AvailableFreeSpace
$http = [long]::MaxValue
$scan = 0L
$actualHelperMs = 0L
$archives = [ordered]@{}
$timings = [ordered]@{}
try {
    foreach ($pin in $fit.packages) {
        $name = $pin.name
        $version = $pin.version
        $file = "$name-$version.tgz"
        $entry = $locked.dependencies[$name]
        if (!$entry -or $entry.version -cne $version -or $entry.depth -ne $pin.depth -or
            $entry.source -cne 'registry' -or $entry.url -cne 'https://packages.unity.com') {
            throw 'Archive request differs from reviewed lock'
        }
        $limits = Get-ArchiveLimits $pin 'PR-025DA'
        $sw = [Diagnostics.Stopwatch]::StartNew()
        if ($offline) {
            $raw = [IO.File]::ReadAllBytes((Join-Path $OfflineArchives $file))
        } else {
            $url = "https://packages.unity.com/$name/-/$file"
            $raw = Get-ApprovedRegistryResponse $url $name $version $limits.compressed
        }
        $fetch = [long][Math]::Ceiling($sw.Elapsed.TotalMilliseconds)
        $http = [Math]::Min($http, 45000 - $fetch)
        $sw.Restart()
        $files = Read-TransitionArchive $pin $raw $entry.dependencies 'PR-025DA'
        $project = [long][Math]::Ceiling($sw.Elapsed.TotalMilliseconds)
        $actualHelperMs += $fetch + $project
        $timings[$name] = @{fetch_ms=$fetch; projection_ms=$project; archive_bytes=$raw.Length; files=$files.Count}
        $archives[$name] = @{files=$files; paths=$limits.paths}
        # The cache suffix is a coordinate-sized fixture. A longer observed provider suffix must be reviewed.
        Expand-Fixture $raw (Join-Path $cache "$name@$version")
        $raw = $null
    }
    $longest = (Get-ChildItem -LiteralPath $cache -File -Recurse -Force |
        ForEach-Object { $_.FullName.Length } | Measure-Object -Maximum).Maximum
    for ($pass = 0; $pass -lt 2; $pass++) {
        $sw = [Diagnostics.Stopwatch]::StartNew()
        Assert-TransitionInstallation (Join-Path $root 'project') $archives $locked $builtIn
        $scan = [Math]::Max($scan, [long][Math]::Ceiling($sw.Elapsed.TotalMilliseconds))
    }
    $actualHelperMs += 2 * $scan
    $process = [Diagnostics.Process]::GetCurrentProcess()
    $used = $startFree - $vol.AvailableFreeSpace
    $disk = [Math]::Min($vol.AvailableFreeSpace, $startFree - [Math]::Max(0,$used))
    $fit.measurements = [ordered]@{
        archives=$timings; longest_path_chars=$longest; starting_free_bytes=$startFree
        fixture_volume_delta_bytes=$used; peak_working_set_bytes=$process.PeakWorkingSet64
        one_scan_ms=$scan; helper_ms=$actualHelperMs; memory_budget_bytes=$HelperMemoryBudgetBytes
        deadline_budget_ms=$HelperDeadlineMilliseconds
    }
    if (!$offline) {
        $fit.provider = @{run_id=$env:GITHUB_RUN_ID; job_id=$env:FIT_JOB_ID; run_attempt=1
            runner_label='windows-2022'; image=$env:ImageVersion; pwsh_sha256=(Get-FileHash (Join-Path $PSHOME 'pwsh.exe')).Hash.ToLowerInvariant()}
        $fit.http = $http
        $fit.installed_tree = $HelperDeadlineMilliseconds - $scan
        $fit.absolute_paths = 259 - $longest
        $fit.memory = $HelperMemoryBudgetBytes - $process.PeakWorkingSet64
        $fit.disk = $disk
        $fit.deadline = $HelperDeadlineMilliseconds - $actualHelperMs
        $fit.measurements.fixture_zip_bytes = $receipt.Length
        $fit.measurements.fixture_xml_bytes = $receiptXmlBytes
        $fit.measurements.fixture_zip_sha256 = (Get-FileHash -LiteralPath $receipt.FullName).Hash.ToLowerInvariant()
        $fit.receipt_transport = [Math]::Min(32768-$receipt.Length,4096-$receiptXmlBytes)
        foreach ($field in 'http','installed_tree','absolute_paths','memory','disk','deadline','receipt_transport') {
            if ($fit[$field] -le 0) { throw "No positive margin for $field" }
        }
    } else {
        foreach ($field in 'provider','http','installed_tree','absolute_paths','memory','disk','deadline','receipt_transport') {
            [void]$fit.Remove($field)
        }
        $fit.offline_fixture = $true
    }
    [void]$fit.Remove('lock_entries')
    [IO.File]::WriteAllText($Output, ($fit | ConvertTo-Json -Depth 24) + "`n")
} finally {
    Remove-Item -LiteralPath $root -Recurse -Force
}
