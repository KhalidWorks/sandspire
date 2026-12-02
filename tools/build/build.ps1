param(
    [string]$Mode = 'Legacy',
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
    if ($summary.phase -ne 'passed') { exit 1 }
}

if ($Mode -eq 'Tests') {
    Invoke-EditMode $UnityPath $ProjectPath $OutputDir $Sha
    exit 0
}
if ($Mode -ne 'Legacy') { throw "Unknown mode: $Mode" }
$P='C:\Users\Ghala\SandspireUnity'
$U='C:\Program Files\Unity\Hub\Editor\6000.6.10f1\Editor\Unity.exe'
Expand-Archive C:\Users\Ghala\mirage-shards\_unity_shots\mu-src.zip -DestinationPath $P -Force
$s='C:\Program Files\Unity\Hub\Editor\6000.6.10f1\Editor\Data\PlaybackEngines\AndroidPlayer'
$env:SANDSPIRE_SDK="$s\SDK"; $env:SANDSPIRE_NDK="$s\NDK"; $env:SANDSPIRE_JDK="$s\OpenJDK"
$o='-Duser.language=en -Duser.country=US -Duser.region=US'
$env:JAVA_TOOL_OPTIONS=$o; $env:SDKMANAGER_OPTS=$o
Remove-Item C:\Users\Ghala\mu-tests.xml -ErrorAction SilentlyContinue
$t=Start-Process -FilePath $U -ArgumentList '-batchmode','-projectPath',$P,'-runTests','-testPlatform','EditMode','-testResults','C:\Users\Ghala\mu-tests.xml','-logFile','C:\Users\Ghala\mu-tests.log' -PassThru
$t.WaitForExit()
if (Test-Path C:\Users\Ghala\mu-tests.xml) { $r=([xml](Get-Content C:\Users\Ghala\mu-tests.xml)).'test-run'; "TESTS $($r.result) total=$($r.total) passed=$($r.passed) failed=$($r.failed)" } else { 'TESTS no result'; Select-String C:\Users\Ghala\mu-tests.log -Pattern 'error CS' | Select -First 5 | % Line }
Remove-Item C:\Users\Ghala\mu-build.log -ErrorAction SilentlyContinue
$p=Start-Process -FilePath $U -ArgumentList '-batchmode','-projectPath',$P,'-buildTarget','Android','-executeMethod','BuildScript.SetupAndBuild','-logFile','C:\Users\Ghala\mu-build.log' -PassThru
$p.WaitForExit()
Select-String C:\Users\Ghala\mu-build.log -Pattern 'SANDSPIRE|error CS' | Select -Last 12 | % Line
if ((Select-String C:\Users\Ghala\mu-build.log -Pattern 'SANDSPIRE BUILD: Succeeded' -Quiet)) { Copy-Item "$P\Builds\Sandspire.apk" C:\Users\Ghala\mirage-shards\_unity_shots\Sandspire.apk -Force; & "$PSScriptRoot\emutest.ps1" }
'ALL DONE'
