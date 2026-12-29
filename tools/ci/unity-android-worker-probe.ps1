$ErrorActionPreference = 'Stop'
if (!$env:AUDIT_IMAGE -or $env:ImageVersion -cne $env:AUDIT_IMAGE -or $env:RUNNER_ARCH -cne 'X64' -or
    $env:RUNNER_DEBUG -eq '1') {
  throw 'Unexpected audit runner'
}
$root = $env:RUNNER_TEMP
$definition = Join-Path $env:GITHUB_WORKSPACE '.github/workflows/unity-android.yml'
$raw = Get-Content -LiteralPath $definition -Raw
function Step($Name) {
  $pattern = '(?m)^      - name: ' + [regex]::Escape($Name) + '\r?\n' +
    '(?:(?!^      - name: ).*\r?\n)*?^        run: \|\r?\n((?:^          .*\r?\n)+)'
  $block = [regex]::Match($raw, $pattern)
  if (!$block.Success) { throw "Protected worker step unavailable: $Name" }
  $block.Groups[1].Value -replace '(?m)^          ', ''
}
function Require($Condition, $Message) { if (!$Condition) { throw $Message } }
function Sha($Path) { (Get-FileHash -LiteralPath $Path).Hash.ToLowerInvariant() }
function HashText($Value) {
  $bytes = [Text.Encoding]::UTF8.GetBytes($Value)
  [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes)).ToLowerInvariant()
}
$end = [DateTimeOffset]::UtcNow.AddMinutes(72)
function Download($Url, $Path, [long]$Limit=8GB) {
  $seconds = [Math]::Min(360,[int][Math]::Floor(($end - [DateTimeOffset]::UtcNow).TotalSeconds))
  Require ($seconds -gt 0) 'Official measurement budget expired'
  $status = & "$env:SystemRoot/System32/curl.exe" --disable --silent --show-error --fail --proto '=https' `
    --max-time $seconds --max-filesize $Limit --output $Path --write-out '%{http_code}' -- $Url
  Require (!$LASTEXITCODE -and $status -ceq '200') 'Official measurement download failed'
  $size = (Get-Item -LiteralPath $Path).Length
  Require ($size -gt 0 -and $size -le $Limit) 'Download exceeds bound'
  Sha $Path
}
function MustFail($Body, $Message) {
  $failure = $null
  try { & $Body } catch { $failure = $_.Exception.Message }
  Require ($failure -like $Message) "Expected protected worker refusal: $Message"
}
$shellHash = Sha ([Environment]::ProcessPath)
if ($env:AUDIT_MEASURE -cne 'true') {
  Require ($shellHash -ceq $env:AUDIT_PWSH) 'PowerShell executable pin differs'
}
$env:PSModulePath = "$PSHOME/Modules;$env:SystemRoot/System32/WindowsPowerShell/v1.0/Modules"
$release = 'https://download.unity3d.com/download_unity/40e81493c67d'
$editorUrl = "$release/Windows64EditorInstaller/UnitySetup64-6000.6.10f1.exe"
$androidUrl = "$release/TargetSupportInstaller/UnitySetup-Android-Support-for-Editor-6000.6.10f1.exe"
$editorExe = "$root/audit-editor.exe"
$editor = Download $editorUrl $editorExe
Require ($editor -ceq $env:AUDIT_EDITOR) 'Editor pin differs'
function Publisher($Path) {
  $sig = Get-AuthenticodeSignature -LiteralPath $Path
  Require ($sig.Status -eq 'Valid') 'Invalid Unity signature'
  $sig.SignerCertificate.GetCertHashString([Security.Cryptography.HashAlgorithmName]::SHA256).ToLowerInvariant()
}
$editorPublisher = Publisher $editorExe
$install = Join-Path $env:ProgramFiles 'SandspireAuditUnity'
$setup = Start-Process $editorExe -ArgumentList "/S /D=$install" -PassThru
if (!$setup.WaitForExit(1200000)) { $setup.Kill($true); throw 'Audit Editor installation timed out' }
Require (!$setup.ExitCode) 'Audit Editor installation failed'
$client = Sha "$install/Editor/Data/Resources/Licensing/Client/Unity.Licensing.Client.exe"
Require ($client -ceq $env:AUDIT_CLIENT) 'Installed client pin differs'
Remove-Item -LiteralPath $editorExe
if ($env:AUDIT_MEASURE -ceq 'true') {
  $androidExe = "$root/audit-android.exe"
  $android = Download $androidUrl $androidExe
  $androidPublisher = Publisher $androidExe
  Remove-Item -LiteralPath $androidExe
  $api = 'https://services.api.unity.com/unity/editor/release/v1/releases?' +
    'version=6000.6.10f1&platform=WINDOWS&architecture=X86_64'
  $releaseFile = "$root/audit-release.json"
  $catalogue = Download $api $releaseFile 2MB
  $entry = @((Get-Content $releaseFile -Raw | ConvertFrom-Json).results | Where-Object {
    $_.version -ceq '6000.6.10f1' -and $_.shortRevision -ceq '40e81493c67d'
  })
  Require ($entry.Count -eq 1) 'Ambiguous release'
  $windows = @($entry[0].downloads | Where-Object {
    $_.platform -ceq 'WINDOWS' -and $_.architecture -ceq 'X86_64' -and $_.url -ceq $editorUrl
  })
  Require ($windows.Count -eq 1) 'Ambiguous Windows download'
  $support = @($windows[0].modules | Where-Object { $_.id -ceq 'android' -and $_.url -ceq $androidUrl })
  Require ($support.Count -eq 1) 'Ambiguous Android support'
  $roots = foreach ($id in @('android-sdk-ndk-tools','android-open-jdk-17.0.21+9')) {
    $match = @($support[0].subModules | Where-Object id -CEQ $id)
    Require ($match.Count -eq 1) 'Missing exact module root'
    $match[0]
  }
  $moduleArchives = @{}; $layouts = @{}
  $selected = @($roots[0]) + @($roots[0].subModules) + @($roots[1])
  $nested = @($selected | Select-Object -Skip 1 | Where-Object subModules)
  Require ($selected.Count -eq 10 -and !$nested.Count) 'Wrong archive set'
  foreach ($row in $selected) {
    $safe = '^https://(download\.unity3d\.com|dl\.google\.com)/[a-zA-Z0-9_./+-]+\.zip$'
    Require ($row.url -cmatch $safe) 'Unsafe catalogue URL'
    Require (!$moduleArchives.ContainsKey($row.url) -and $moduleArchives.Count -lt 24) 'Ambiguous module'
    $zip = "$root/audit-module.zip"
    $moduleArchives[$row.url] = Download $row.url $zip
    $archive = [IO.Compression.ZipFile]::OpenRead($zip)
    try {
      Require ($archive.Entries.Count -gt 0 -and $archive.Entries.Count -le 250000) 'Archive entry count differs'
      $roots = @($archive.Entries | ForEach-Object { $_.FullName.Split('/')[0] } | Sort-Object -Unique)
      $markers = @($archive.Entries | Where-Object {
        $_.FullName -cmatch '(?:^|/)(bin/(?:java|cmake)[.]exe|source[.]properties|release|android[.]jar)$'
      } | Select-Object -ExpandProperty FullName)
      Require ($roots.Count -le 512 -and $markers.Count -le 512) 'Archive survey exceeds bounds'
      $layouts[$row.id] = @{roots=$roots; markers=$markers; entries=$archive.Entries.Count}
    } finally { $archive.Dispose(); Remove-Item -LiteralPath $zip }
  }
  @{editor=$editor; client=$client; android=$android; editorPublisher=$editorPublisher
    androidPublisher=$androidPublisher; catalogue=$catalogue; image=$env:ImageVersion
    pwsh_sha256=$shellHash; pwsh_version=$PSVersionTable.PSVersion.ToString()
    moduleArchives=$moduleArchives; layouts=$layouts} |
    ConvertTo-Json -Depth 6 | Set-Content -LiteralPath "$root/official-android-measurements.json"
  return
}
# Use the controller's canonical YAML projection and JSON serialization.
$python = (Get-Command python.exe -CommandType Application).Source
& $python -c 'import sys; sys.exit(sys.version_info < (3, 9))'
Require (!$LASTEXITCODE) 'Python 3.9 or later required for the worker projection'
$digest = @'
import hashlib, json, pathlib, re, sys
names = {"Qualify pinned PowerShell", "Activate Personal license", "Verify activation cleanup boundary",
         "Run isolated Android", "Return Personal license", "Verify released seat"}
source = pathlib.Path(sys.argv[1]).read_text(encoding="utf-8")
chosen = []
for block in re.split(r"(?m)^      - name: ", source)[1:]:
    name, _, body = block.partition("\n")
    if name not in names:
        continue
    header, separator, script = body.partition("        run: |\n")
    if not separator or not script.endswith("\n"):
        raise ValueError("Unexpected protected step script")
    step = {"name": name}
    for line in header.splitlines():
        key, sep, value = line.removeprefix("        ").partition(": ")
        if not sep or key in step or key not in ("id", "if", "env", "shell", "working-directory"):
            raise ValueError("Unexpected protected step field")
        if key == "env":
            pairs = re.findall(r"(\w+): '([^']+)'", value)
            if not pairs or len(dict(pairs)) != len(pairs) or value != (
                "{" + ", ".join(f"{key}: '{item}'" for key, item in pairs) + "}"
            ):
                raise ValueError("Unexpected protected environment")
            value = dict(pairs)
        step[key] = value
    if any(not line.startswith("          ") for line in script.splitlines()):
        raise ValueError("Unexpected protected script indentation")
    step["run"] = "".join(line[10:] for line in script.splitlines(keepends=True))
    chosen.append(step)
if len(chosen) != len(names) or {s["name"] for s in chosen} != names:
    raise ValueError("Wrong protected worker step set")
print(hashlib.sha256((json.dumps(chosen, ensure_ascii=False, indent=2, sort_keys=True)+"\n").encode()).hexdigest())
'@ | & $python - $definition
Require (!$LASTEXITCODE -and $digest -cmatch '\A[0-9a-f]{64}\z') 'Cannot bind exact worker digest'
& ([scriptblock]::Create((Step 'Qualify pinned PowerShell')))
$dummy = Join-Path $root 'Unity.Licensing.Client.exe'
$csc = "$env:SystemRoot/Microsoft.NET/Framework64/v4.0.30319/csc.exe"
Require (Test-Path -LiteralPath $csc -PathType Leaf) 'Windows x64 Framework compiler is missing'
$source = Join-Path $PSScriptRoot 'UnityAndroidWorkerProbe.cs'
& $csc /nologo /target:exe /reference:System.Management.dll "/out:$dummy" $source
Require (!$LASTEXITCODE) 'Stand-in compilation failed'
$env:UNITY_LICENSING_CLIENT_PATH = $dummy
$env:LICENSE_CLIENT_SHA256 = Sha $dummy
$env:DEADLINE = [DateTimeOffset]::UtcNow.AddMinutes(12).ToString('o')
$env:ATTEMPT = 'probe'
$env:ISOLATION = ''
$env:ProgramData = (New-Item -ItemType Directory "$root/probe-machine").FullName
$env:LOCALAPPDATA = $env:APPDATA = $env:USERPROFILE = $env:ProgramData
$env:EXPECTED_EMPTY_SEAT = HashText 'dummy-empty-seat'
$env:TEMP = $env:TMP = $root
$activationSource = Step 'Activate Personal license'
$activation = [scriptblock]::Create($activationSource)
$return = [scriptblock]::Create((Step 'Return Personal license'))
$verify = [scriptblock]::Create((Step 'Verify released seat'))
$scratch = "$root/unity-license-scratch"
function CredentialCase($Mode) {
  $env:UNITY_USERNAME = 'probe user '' " & | ; $'
  $env:UNITY_PASSWORD = 'probe pass " ^ % \'
  $contains = $activationSource.Contains($env:UNITY_USERNAME) -or $activationSource.Contains($env:UNITY_PASSWORD)
  Require (!$contains) 'Credentials in wrapper source'
  $env:AUDIT_CASE = $Mode
}
MustFail $activation '*Missing Unity credentials*'
CredentialCase 'nonzero'
$good = $env:LICENSE_CLIENT_SHA256
$env:LICENSE_CLIENT_SHA256 = '0' * 64
MustFail $activation '*digest mismatch before activation'
Require (!(Test-Path $scratch)) 'Invalid executable reached activation'
$env:LICENSE_CLIENT_SHA256 = $good
$hidden = @(MustFail $activation '*activation failed' *>&1)
Require (!$hidden.Count -and (Test-Path "$scratch/argv.ok")) 'Native argv, exit status or suppression differs'
$env:TEMP = $env:TMP = $root
Remove-Item -LiteralPath $scratch -Recurse -Force
CredentialCase 'timeout'
$watch = [Diagnostics.Stopwatch]::StartNew()
$hidden = @(MustFail $activation '*activation timed out' *>&1)
$seconds = $watch.Elapsed.TotalSeconds
Require (!$hidden.Count -and $seconds -ge 119 -and $seconds -lt 145) 'Timeout differs'
$idOfChild = [int](Get-Content "$scratch/descendant.pid")
if (Get-Process -Id $idOfChild -ErrorAction SilentlyContinue) {
  Wait-Process -Id $idOfChild -Timeout 5 -ErrorAction Stop
}
Require (!(Get-Process -Id $idOfChild -ErrorAction SilentlyContinue)) 'Descendant survived timeout'
Require (!(Test-Path "$root/unity-license-probe/license-receipt.json")) 'Uncertain activation produced a receipt'
$env:TEMP = $env:TMP = $root
Remove-Item -LiteralPath $scratch -Recurse -Force
CredentialCase 'success'
$hidden = @(& $activation *>&1)
Require (!$hidden.Count -and (Test-Path "$scratch/argv.ok")) 'Activation output or argv differs'
$env:TEMP = $env:TMP = $root
$env:LICENSE_SCRATCH = $scratch
$registry = 'HKCU:/Software/SandspireWorkerProbe-' + [guid]::NewGuid().ToString('N')
$cleanupText = (Step 'Verify activation cleanup boundary').Replace(
  'HKCU:/Software/Unity Technologies', "$registry/Editor").Replace('HKCU:/Software/UnityHub', "$registry/Hub")
$cleanup = [scriptblock]::Create($cleanupText)
$machineGrant = "$env:ProgramData/Unity/Unity_lic.ulf"
Move-Item -LiteralPath $machineGrant -Destination "$root/stand-in.ulf"
MustFail $cleanup '*Missing machine-bound Unity license grant*'
Move-Item -LiteralPath "$root/stand-in.ulf" -Destination $machineGrant
& $cleanup
Require (!(Test-Path $scratch) -and (Test-Path "$env:ProgramData/Unity/Unity_lic.ulf")) 'Cleanup boundary differs'
MustFail $verify '*grant exists True*'
Push-Location $root
try {
  $hidden = @(& $return *>&1)
  Require (!$hidden.Count -and (Test-Path "$root/return.ok")) 'Return argv or output differs'
  $env:AUDIT_CASE = 'oversize'
  MustFail $verify '*query failed*'
  $env:AUDIT_CASE = 'stale'
  MustFail $verify '*Unable to verify the released seat*'
  $env:AUDIT_CASE = 'success'
  & $verify
} finally { Pop-Location }
$receipt = Get-Content "$root/unity-license-probe/license-receipt.json" -Raw | ConvertFrom-Json
$allowedModules = "$PSHOME/Modules;$env:SystemRoot/System32/WindowsPowerShell/v1.0/Modules"
foreach ($name in @('Microsoft.PowerShell.LocalAccounts','NetSecurity')) {
  $modules = @(Get-Module -ListAvailable -Name $name)
  Require ($modules.Count -eq 1 -and ($allowedModules.Split(';') | Where-Object {
    $modules[0].Path.StartsWith((Convert-Path -LiteralPath $_) + '\',[StringComparison]::OrdinalIgnoreCase)
  })) "Unpinned system module: $name"
}
$grantExists = Test-Path "$env:ProgramData/Unity/Unity_lic.ulf"
Require ($receipt.evidence_sha256 -ceq $env:EXPECTED_EMPTY_SEAT -and !$grantExists) 'Seat evidence differs'
$worker = Step 'Run isolated Android'
$invoke = [regex]::Match($worker, '(?ms)^function Invoke-CandidateProcess\(.*?^\}(?=\r?$)')
Require $invoke.Success 'Isolated worker boundary missing'
. ([scriptblock]::Create($invoke.Value))
$name = 'ss-audit-' + [guid]::NewGuid().ToString('N').Substring(0,8)
$password = ConvertTo-SecureString ([guid]::NewGuid().ToString('N') + 'aA!7') -AsPlainText -Force
$isolated = (New-Item -ItemType Directory "$root/probe-isolated").FullName
Copy-Item -LiteralPath $dummy -Destination $isolated
$probeBody = [regex]::Match($worker, '(?ms)^\s*\$probe = @''\r?\n(.*?)\r?\n''@')
Require $probeBody.Success 'Protected firewall control is missing'
$ip = [Net.Dns]::GetHostAddresses('github.com') | Where-Object AddressFamily -EQ InterNetwork | Select-Object -First 1
Require ($null -ne $ip) 'No IPv4 address for the dummy firewall control'
$networkProbe = "$isolated/egress.ps1"
Set-Content -LiteralPath $networkProbe ($probeBody.Groups[1].Value.Replace('PROBE_IP', $ip.IPAddressToString))
$user = New-LocalUser -Name $name -Password $password
$profile = $roaming = $local = $packageCache = $temp = $outputs = $isolated
$env:CANDIDATE = 'dummy-source'
$env:ANDROID_ROOT = $root
$env:AUDIT_CANARY = 'must not reach isolated child'
$acl = "$env:SystemRoot/System32/icacls.exe"
try {
  $readOnly = "*$($user.SID.Value):(OI)(CI)(RX)"
  & $acl $isolated /inheritance:r /grant '*S-1-5-32-544:(OI)(CI)(F)' $readOnly /Q | Out-Null
  Require (!$LASTEXITCODE) 'Cannot restrict the isolated probe directory'
  $code = Invoke-CandidateProcess "$isolated/Unity.Licensing.Client.exe" $isolated @('--isolated') 15
  Require ($code -eq 0) 'Isolated child inherited authority or could write its executable directory'
  $shell = [Environment]::ProcessPath
  $probeArgs = @('-NoLogo','-NoProfile','-NonInteractive','-File',$networkProbe)
  Require ((Invoke-CandidateProcess $shell $isolated $probeArgs 15) -eq 0) 'Dummy egress positive control failed'
  $localUser = "D:(A;;CC;;;$($user.SID.Value))"
  $rule = @{Name=$name; DisplayName=$name; Direction='Outbound'; Action='Block'; Profile='Any'; LocalUser=$localUser}
  try {
    Set-NetFirewallProfile -Profile Domain,Private,Public -Enabled True
    New-NetFirewallRule @rule | Out-Null
    Require ((Invoke-CandidateProcess $shell $isolated $probeArgs 15) -eq 73) 'Dummy egress block failed'
  } finally {
    Get-NetFirewallRule -Name $name -ErrorAction SilentlyContinue | Remove-NetFirewallRule
  }
  Require ((Invoke-CandidateProcess $shell $isolated $probeArgs 15) -eq 0) 'Dummy egress recovery control failed'
} finally {
  Remove-LocalUser -SID $user.SID
  Remove-Item -LiteralPath $isolated -Recurse -Force
}
# The controller verifies its fence independently of the hosted dummy worker.
$checks = @{
  inherited_environment=$true; native_argv=$true; executable_and_module_pinning=$true; no_credentials_in_script=$true
  output_suppression=$true; exit_status=$true; timeout=$true; process_tree_death=$true; cleanup=$true
  license_return=$true; entitlement_check=$true
}
@{schema=1; image=$env:ImageVersion; runner_label='windows-2022'; client_sha256=$client; worker_sha256=$digest
  mode='native-dummy-credentials-no-unity'; pwsh_sha256=$shellHash; checks=$checks
  run_id=[long]$env:GITHUB_RUN_ID; job_id=[long]$env:AUDIT_JOB_ID; run_attempt=1; repository=$env:GITHUB_REPOSITORY} |
  ConvertTo-Json -Depth 4 | Set-Content -LiteralPath "$root/worker-audit.json"
