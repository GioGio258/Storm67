#Requires -Version 7.2
# The Runtime suite drives an isolated player using the Unity OpenXR mock
# runtime. Player runs the distributable with no special native plug-ins.
[CmdletBinding()]
param(
    [ValidateSet('Runtime','Player')][string]$Suite='Player',
    [ValidatePattern('^[A-Za-z0-9_-]+$')][string]$Label='PC',
    [switch]$Shots,
    [switch]$Offline
)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$root=(Get-Item -LiteralPath (Join-Path $PSScriptRoot '..')).FullName
$logs=Join-Path $root 'Logs'
$runtime=$Suite -eq 'Runtime'
$dir=if($runtime){Join-Path $logs 'OpenXRTest67'}else{Join-Path $root 'PCVR'}
$exe=Join-Path $dir '67风云-PCVR.exe'
$data=Join-Path $dir '67风云-PCVR_Data'
[void][IO.Directory]::CreateDirectory($logs)
if(!(Test-Path -LiteralPath $exe -PathType Leaf)){throw "请先构建 $exe"}
if((Get-Item -LiteralPath $logs).Attributes.HasFlag([IO.FileAttributes]::ReparsePoint)){throw '日志目录异常'}
if(Get-Process -Name '67风云-PCVR' -ErrorAction SilentlyContinue|Where-Object Path -EQ $exe){throw "请先退出 $exe"}
if($runtime){
    foreach($dll in 'ConformanceAutomationExt.dll','mock_runtime.dll','mock_api.dll'){
        if(!(Test-Path -LiteralPath "$data\Plugins\x86_64\$dll")){throw "请用 -Stage TestRuntime 生成测试程序，缺少 $dll"}
    }
    $cases=[ordered]@{
        OpenWake='-s67-xrcheck -small -low'
        OpenStrip='-s67-xrcheck -strip -breach -small -low'
    }
}else{
    & (Join-Path $PSScriptRoot 'PCVR67.ps1') -Stage Verify
    $cases=[ordered]@{
        Gate='-s67-gatecheck'
        SimWake='-s67-previewcheck -small -low'
        SimStrip='-s67-previewcheck -strip -breach -small -low'
        PicoWake='-s67-pico -small -low'
        PicoStrip='-s67-pico -strip -breach -small -low'
        PicoWakeBreach='-s67-pico -amber -breach'
        PicoStripConquest='-s67-pico -strip -full -fine -amber'
        PicoCycle='-s67-pico -pico-cycle -small -low'
    }
    # Only attempt a deliberately unsuccessful connection if requested.
    if($Offline){$cases.Gate+=' -s67-nohead'}
}
$summary=Join-Path $logs "$Label-$Suite.txt"
function Write-Result([string]$Line){
    Add-Content -LiteralPath $summary -Value $Line -Encoding utf8
    Write-Output $Line
}
$code=(Get-FileHash -LiteralPath "$data\Managed\Assembly-CSharp.dll").Hash
Set-Content -LiteralPath $summary -Value "S67_PC_BUILD $Suite DLL=$code" -Encoding utf8
$passed=$failed=$total=0
foreach($case in $cases.GetEnumerator()){
    $id=$case.Key
    $out=Join-Path $logs "$Label-$id.log"
    $params=$case.Value+' -screen-fullscreen 0 -screen-width 1440 -screen-height 810 -force-d3d11 -logFile "'+$out+'"'
    if(!$Shots -or $id -in 'PicoWakeBreach','PicoStripConquest','PicoCycle'){$params+=' -skipshots'}
    $p=Start-Process -FilePath $exe -WorkingDirectory $dir -ArgumentList $params -WindowStyle Hidden -PassThru
    if(!$p.WaitForExit(240000)){throw "测试未按时结束，请查看 $out 与进程 $($p.Id)"}
    $p.WaitForExit()
    $log=Get-Content -LiteralPath $out -Raw -Encoding utf8
    $mark=[regex]::Match($log,'(?m)^S67_DONE checks=(\d+) failures=0\b')
    $count=if($mark.Success){[int]$mark.Groups[1].Value}else{0}
    $ok=$p.ExitCode -eq 0 -and $log -notmatch '(?m)^FAIL |^\w*Exception:|^Unhandled Exception|Assertion failed|^Shader error|^The referenced script|^A scripted object .*could not be loaded|^S67_PC_MOCK_FAILED'
    if($id -eq 'Gate'){
        $ok=$ok -and $log.Contains('S67_PC_GATE_OK ') -and (!$Offline -or $log.Contains('S67_PC_OFFLINE_OK'))
        $count=if($Offline){2}else{1}
    }else{
        $ok=$ok -and $count -gt 0
        if($runtime){
            $ok=$ok -and $log.Contains('S67_PC_OPENXR name=Unity Mock Runtime') -and $log.Contains('S67_PC_MOCK_OK ') -and
                $log.Contains('PASS OpenXR HMD six degree pose') -and $log.Contains('PASS OpenXR images differ') -and
                $log.Contains('PASS dashboard pauses play') -and $log.Contains('PASS controller resumes after focus loss')
        }elseif($id.StartsWith('Sim')){
            $ok=$ok -and $log.Contains('S67_PC_SIMULATION ') -and $log.Contains('PASS simulated stereo baseline')
        }else{
            $ok=$ok -and $log.Contains('S67_PICO_SIMULATION ') -and !$log.Contains('S67_APK_MAP ')
            if($id -eq 'PicoCycle'){$ok=$ok -and $log.Contains('S67_PICO_SIMULATION map cycle')}
        }
    }
    if($ok){
        $passed++;$total+=$count
        Write-Result "PASS $id checks=$count exit=$($p.ExitCode)"
        foreach($line in ($log -split '\r?\n' -match '^S67_PC_(TEXTURE|MOVED|OFFLINE_OK|GATE_OK|OPENXR|MOCK_DISPLAY|SIMULATION|MOCK_OK)|^S67_PICO_SIMULATION |^PASS OpenXR images differ')){
            Write-Result $line
        }
    }else{
        $failed++
        Write-Result "FAIL $id exit=$($p.ExitCode) log=$out"
        Select-String -LiteralPath $out -Pattern '^FAIL |Exception|Shader error|S67_DONE'|Select-Object -First 6|ForEach-Object {$_.Line}
    }
}
Write-Result "S67_PC_SUITE name=$Suite passed=$passed failed=$failed checks=$total"
if($failed){throw "请查看 $summary"}
