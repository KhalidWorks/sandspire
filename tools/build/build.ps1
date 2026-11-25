$P='C:\Users\Ghala\MirageUnity'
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
if ((Select-String C:\Users\Ghala\mu-build.log -Pattern 'SANDSPIRE BUILD: Succeeded' -Quiet)) { Copy-Item "$P\Builds\Sandspire.apk" C:\Users\Ghala\mirage-shards\_unity_shots\Sandspire.apk -Force; & C:\Users\Ghala\mu-tools\emutest.ps1 }
'ALL DONE'
