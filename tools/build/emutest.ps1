$adb="$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe"
$out='C:\Users\Ghala\mirage-shards\_unity_shots'
function Shot($n) { & $adb shell screencap -p /sdcard/$n.png; & $adb pull /sdcard/$n.png "$out\$n.png" | Out-Null }
& $adb start-server; & $adb wait-for-device; Start-Sleep 3
for($i=0;$i -lt 3;$i++){ $r = & $adb install -r C:\Users\Ghala\MirageUnity\Builds\MirageU.apk 2>&1; "$r"; if ("$r" -match 'Success') { break }; Start-Sleep 5 }
& $adb shell am force-stop com.khalid.mirageshards.unity
& $adb logcat -c
& $adb shell monkey -p com.khalid.mirageshards.unity -c android.intent.category.LAUNCHER 1 | Out-Null
Start-Sleep 45
Shot 't0'
& $adb shell input swipe 500 1400 650 1090 60
Shot 't1'
& $adb shell input swipe 500 1400 660 1100 60
Shot 't2'
& $adb shell input swipe 700 1400 300 1050 60
& $adb shell input swipe 700 1400 300 1050 60
Shot 't3'
Start-Sleep 4
Shot 't4'
& $adb shell input tap 961 130
Start-Sleep 3
Shot 't5'
& $adb shell input tap 540 942
Start-Sleep 3
Shot 't6'
& $adb logcat -d -s Unity:* | Select-String 'Exception|MIRAGE' | Select -Last 25
'done'
