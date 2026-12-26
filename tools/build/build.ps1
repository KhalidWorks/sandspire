param(
    [string]$Mode = 'All',
    [string]$UnityPath,
    [string]$ProjectPath,
    [string]$OutputDir,
    [string]$Sha
)

function Assert-GitState {
    param([string]$Project, [string]$Expected)
    $head = & git -C $Project rev-parse --verify HEAD 2>&1
    if ($LASTEXITCODE -ne 0 -or "$head" -cne $Expected) { throw 'Git HEAD unavailable or changed' }
    $dirty = & git -C $Project status --porcelain --untracked-files=no 2>&1
    if ($LASTEXITCODE -ne 0) { throw 'Git status unavailable' }
    if ($dirty) { throw 'Tracked files are dirty' }
}

function Read-TestResult {
    param([string]$Path, [hashtable]$Summary)
    if (!(Test-Path -LiteralPath $Path -PathType Leaf)) { throw 'Test XML missing' }
    try { [xml]$xml = Get-Content -LiteralPath $Path -Raw -ErrorAction Stop }
    catch { throw "Test XML malformed: $_" }
    $run = $xml.'test-run'
    if (!$run) { throw 'Test XML has no test-run' }
    foreach ($key in @('total', 'passed', 'failed', 'skipped', 'inconclusive')) {
        $value = 0
        if (![int]::TryParse($run.GetAttribute($key), [ref]$value) -or $value -lt 0) {
            throw "Invalid test XML count: $key"
        }
        $Summary[$key] = $value
    }
    $duration = 0.0
    $style = [System.Globalization.NumberStyles]::Float
    $culture = [System.Globalization.CultureInfo]::InvariantCulture
    if (![double]::TryParse($run.GetAttribute('duration'), $style, $culture, [ref]$duration) -or
        [double]::IsNaN($duration) -or [double]::IsInfinity($duration) -or $duration -lt 0) {
        throw 'Invalid test XML duration'
    }
    $Summary.duration = $duration
    if ($run.result -cne 'Passed') { throw 'Test XML result is not Passed' }
    if ($Summary.passed -le 0 -or $Summary.failed -ne 0 -or $Summary.inconclusive -ne 0 -or
        $Summary.total -ne ($Summary.passed + $Summary.failed + $Summary.skipped + $Summary.inconclusive)) {
        throw 'Test XML counts are inconsistent or no tests executed'
    }
}

function New-TestAttempt {
    param([string]$Project, [string]$Output)
    if (!$Output) { throw 'OutputDir is required' }
    $root = [IO.Path]::GetFullPath($Output)
    $gitRoot = & git -C $Project rev-parse --show-toplevel 2>&1
    if ($LASTEXITCODE -ne 0) { throw 'Git worktree unavailable' }
    $worktree = [IO.Path]::GetFullPath("$gitRoot").TrimEnd([IO.Path]::DirectorySeparatorChar)
    $prefix = $worktree + [IO.Path]::DirectorySeparatorChar
    if ($root.Equals($worktree, [StringComparison]::OrdinalIgnoreCase) -or
        $root.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) {
        throw 'OutputDir must be outside the Git worktree'
    }
    $path = Join-Path $root ([guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $path -ErrorAction Stop | Out-Null
    return $path
}

function Assert-EditorIdentity {
    param([string]$Editor, [string]$Version, [string]$Revision)
    if ($Version -cne '6000.6.10f1' -or $Revision -cne '40e81493c67d') { throw 'Unity lock mismatch' }
    if (!(Test-Path -LiteralPath $Editor -PathType Leaf)) { throw 'Unity editor executable unavailable' }
    $info = [Diagnostics.FileVersionInfo]::GetVersionInfo((Resolve-Path -LiteralPath $Editor).Path)
    $identity = "$($info.FileVersion) $($info.ProductVersion)"
    if (!$identity.Contains($Version) -or !$identity.Contains($Revision)) {
        throw "Unity version mismatch or unavailable: $identity"
    }
}

function Start-UnityTests {
    param([string]$Editor, [string]$Project, [hashtable]$Summary)
    $quotedProject = '"' + ($Project -replace '(\\+)$', '$1$1') + '"'
    $quotedXml = '"' + $Summary.xml + '"'
    $quotedLog = '"' + $Summary.log + '"'
    $arguments = @('-batchmode', '-projectPath', $quotedProject, '-runTests', '-testPlatform', 'EditMode',
        '-testResults', $quotedXml, '-logFile', $quotedLog)
    $process = Start-Process -FilePath $Editor -ArgumentList $arguments -PassThru -ErrorAction Stop
    $process.WaitForExit()
    $Summary.unityExitCode = $process.ExitCode
}

function Invoke-EditMode {
    param([string]$Editor, [string]$Project, [string]$Output, [string]$Commit)
    $summary = @{ unity = $Editor; version = 'unavailable'; revision = 'unavailable'; sha = $Commit
        phase = 'failed'; unityExitCode = 'unavailable'; log = 'unavailable'; xml = 'unavailable'
        total = 'unavailable'; passed = 'unavailable'; failed = 'unavailable'; skipped = 'unavailable'
        inconclusive = 'unavailable'; duration = 'unavailable'; reason = 'unavailable' }
    $attempt = $null
    try {
        $attempt = New-TestAttempt $Project $Output
        $summary.log = Join-Path $attempt 'unity.log'
        $summary.xml = Join-Path $attempt 'results.xml'
        if ($Commit -cnotmatch '^[0-9a-f]{40}$') { throw 'Sha must be 40 lowercase hexadecimal characters' }
        Assert-GitState $Project $Commit
        $lock = Get-Content -LiteralPath (Join-Path $Project 'ProjectSettings/ProjectVersion.txt') -Raw
        if ($lock -notmatch 'm_EditorVersionWithRevision:\s*(\S+)\s*\(([0-9a-f]+)\)') {
            throw 'Project Unity lock is invalid'
        }
        $summary.version = $Matches[1]; $summary.revision = $Matches[2]
        Assert-EditorIdentity $Editor $summary.version $summary.revision
        try {
            Start-UnityTests $Editor $Project $summary
        } finally { Assert-GitState $Project $Commit }
        if ($summary.unityExitCode -ne 0) { throw "Unity exited with code $($summary.unityExitCode)" }
        if (!(Test-Path -LiteralPath $summary.log -PathType Leaf)) { throw 'Unity log missing' }
        Read-TestResult $summary.xml $summary
        $summary.phase = 'passed'; $summary.reason = 'none'
    } catch { $summary.reason = "$_" }
    $report = $summary | ConvertTo-Json
    if ($attempt) { $report | Set-Content -LiteralPath (Join-Path $attempt 'summary.json') }
    Write-Host $report
    return ($summary.phase -eq 'passed')
}

function Assert-Apk {
    param([hashtable]$Summary, [string]$Commit)
    if (!(Test-Path -LiteralPath $Summary.apk -PathType Leaf)) { throw 'APK missing' }
    $Summary.bytes = (Get-Item -LiteralPath $Summary.apk).Length
    if ($Summary.bytes -le 0) { throw 'APK empty' }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $archive = [IO.Compression.ZipFile]::OpenRead($Summary.apk)
    try {
        $entries = @($archive.Entries | Where-Object { $_.FullName -ceq 'assets/sandspire-sha.txt' })
        if ($entries.Count -ne 1) { throw 'APK SHA stamp missing or duplicated' }
        $reader = [IO.StreamReader]::new($entries[0].Open())
        try { $stamp = $reader.ReadToEnd().TrimEnd([char[]]"`r`n") }
        finally { $reader.Dispose() }
        $Summary.stamp = if ($stamp -ceq $Commit) { 'matched' } else { 'mismatch' }
        if ($Summary.stamp -ne 'matched') { throw 'APK SHA stamp mismatch' }
    } finally { $archive.Dispose() }
}

function Start-AndroidBuild {
    param([string]$Editor, [string]$Project, [hashtable]$Summary)
    $quotedProject = '"' + ($Project -replace '(\\+)$', '$1$1') + '"'
    $quotedLog = '"' + $Summary.log + '"'
    $arguments = @('-batchmode', '-projectPath', $quotedProject, '-buildTarget', 'Android',
        '-executeMethod', 'Sandspire.Editor.BuildTools.BuildScript.BuildTrustedAndroid', '-logFile', $quotedLog)
    $process = Start-Process -FilePath $Editor -ArgumentList $arguments -PassThru -ErrorAction Stop
    $process.WaitForExit()
    $Summary.unityExitCode = $process.ExitCode
}

function Invoke-Android {
    param([string]$Editor, [string]$Project, [string]$Output, [string]$Commit)
    $summary = @{ unity = $Editor; version = 'unavailable'; revision = 'unavailable'; sha = $Commit
        phase = 'failed'; unityExitCode = 'unavailable'; log = 'unavailable'; apk = 'unavailable'
        bytes = 'unavailable'; stamp = 'unavailable'; reason = 'unavailable' }
    $attempt = $null
    try {
        $attempt = New-TestAttempt $Project $Output
        $summary.log = Join-Path $attempt 'unity.log'
        $summary.apk = Join-Path $attempt 'Sandspire.apk'
        if ($Commit -cnotmatch '^[0-9a-f]{40}$') { throw 'Sha must be 40 lowercase hexadecimal characters' }
        Assert-GitState $Project $Commit
        $lock = Get-Content -LiteralPath (Join-Path $Project 'ProjectSettings/ProjectVersion.txt') -Raw
        if ($lock -notmatch 'm_EditorVersionWithRevision:\s*(\S+)\s*\(([0-9a-f]+)\)') {
            throw 'Project Unity lock is invalid'
        }
        $summary.version = $Matches[1]; $summary.revision = $Matches[2]
        Assert-EditorIdentity $Editor $summary.version $summary.revision
        $android = Join-Path (Split-Path -Parent $Editor) 'Data/PlaybackEngines/AndroidPlayer'
        $env:SANDSPIRE_SDK = Join-Path $android 'SDK'; $env:SANDSPIRE_NDK = Join-Path $android 'NDK'
        $env:SANDSPIRE_JDK = Join-Path $android 'OpenJDK'
        foreach ($path in @($env:SANDSPIRE_SDK, $env:SANDSPIRE_NDK, $env:SANDSPIRE_JDK)) {
            if (!(Test-Path -LiteralPath $path -PathType Container)) { throw "Android tool unavailable: $path" }
        }
        $env:JAVA_TOOL_OPTIONS = '-Duser.language=en -Duser.country=US -Duser.region=US'
        $env:SDKMANAGER_OPTS = $env:JAVA_TOOL_OPTIONS
        $env:SANDSPIRE_SHA = $Commit; $env:SANDSPIRE_APK = $summary.apk
        try { Start-AndroidBuild $Editor $Project $summary }
        finally { Assert-GitState $Project $Commit }
        if ($summary.unityExitCode -ne 0) { throw "Unity exited with code $($summary.unityExitCode)" }
        if (!(Test-Path -LiteralPath $summary.log -PathType Leaf)) { throw 'Unity log missing' }
        Assert-Apk $summary $Commit
        $summary.phase = 'passed'; $summary.reason = 'none'
    } catch { $summary.reason = "$_" }
    $report = $summary | ConvertTo-Json
    if ($attempt) { $report | Set-Content -LiteralPath (Join-Path $attempt 'summary.json') }
    Write-Host $report
    return ($summary.phase -eq 'passed')
}

if ($Mode -notin @('Tests', 'Android', 'All')) { throw "Unknown mode: $Mode" }
$tests = $true; $android = $true
if ($Mode -eq 'Android') { Write-Host 'Tests: NOT RUN (mode Android)' }
else { $tests = Invoke-EditMode $UnityPath $ProjectPath $OutputDir $Sha }
if ($Mode -eq 'Tests') { Write-Host 'Android: NOT RUN (mode Tests)' }
elseif (!$tests) { Write-Host 'Android: NOT RUN (tests failed)' }
else { $android = Invoke-Android $UnityPath $ProjectPath $OutputDir $Sha }
if (!$tests -or !$android) { exit 1 }
exit 0
