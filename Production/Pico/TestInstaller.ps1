#Requires -Version 7.2
# Only a synthetic bridge and a ten-byte text file are passed to the installer copy.
[CmdletBinding()]param()
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$root=(Get-Item -LiteralPath (Join-Path $PSScriptRoot '..\..')).FullName
$logs=Join-Path $root 'Logs'
[void][IO.Directory]::CreateDirectory($logs)
if((Get-Item -LiteralPath $logs).Attributes.HasFlag([IO.FileAttributes]::ReparsePoint)){throw '日志目录已重定向'}
$dir=Join-Path $logs ('QA67-'+[Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($dir)
$app=Join-Path $dir '安装到PICO.exe'
$bridge=Join-Path $dir 'Response.exe'
$sample=Join-Path $dir '67风云-PICO4Ultra.apk'
$trace=Join-Path $dir 'received.txt'
$passed=0
function Test-LocalInstaller([string]$Id,[string]$Operation,[string]$Expect,[int]$Code=0,[bool]$Transfer=$false){
    if(!(Test-Path -LiteralPath $bridge -PathType Leaf)){throw '缺少模拟响应程序'}
    [IO.File]::WriteAllText($trace,'')
    $start=[Diagnostics.ProcessStartInfo]::new($app)
    $start.UseShellExecute=$false
    $start.WorkingDirectory=$dir
    $start.WindowStyle='Hidden'
    $start.CreateNoWindow=$true
    $start.RedirectStandardOutput=$start.RedirectStandardError=$true
    $start.StandardOutputEncoding=$start.StandardErrorEncoding=[Text.Encoding]::UTF8
    $start.Environment['S67_CASE']=$Id
    foreach($item in "--$Operation",'--adb',$bridge){$start.ArgumentList.Add($item)}
    $job=[Diagnostics.Process]::Start($start)
    $msg=$job.StandardOutput.ReadToEndAsync()
    $err=$job.StandardError.ReadToEndAsync()
    if(!$job.WaitForExit(35000)){throw "超时 $Id"}
    $output=$msg.Result+' '+$err.Result
    $calls=[IO.File]::ReadAllText($trace)
    if($job.ExitCode -ne $Code -or !$output.Contains($Expect) -or
       $calls.Contains('install -r ') -ne $Transfer -or
       $calls -match 'uninstall|pm clear|shell rm|kill-server' -or
       @(Get-ChildItem -LiteralPath $dir -Filter 'Storm67-*.apk').Count -ne 0){
        throw "检查失败 $Id code=$($job.ExitCode) $output $calls"
    }
    if($Id -eq 'damaged' -and $calls){throw '内容校验应先于设备查询'}
    if($Id -eq 'ready' -and !$calls.Contains('shell am start -W -n com.blockworld.storm67.pico/com.unity3d.player.UnityPlayerActivity')){throw '启动参数不符'}
    if($Id -eq 'replaced' -and $calls.Contains('shell am start')){throw '目标设备已改变'}
    $job.Dispose()
    $script:passed++
    Write-Output "PASS simulated installer $Id"
}
try{
    Copy-Item -LiteralPath "$root\PICO\安装到PICO.exe" -Destination $app
    [IO.File]::WriteAllText($sample,'fixture-67')
    [IO.File]::WriteAllText(($sample+'.sha256'),(Get-FileHash -LiteralPath $sample).Hash+'  67风云-PICO4Ultra.apk')
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:exe /codepage:65001 "/out:$bridge" "$PSScriptRoot\InstallerResponses.cs"
    if($LASTEXITCODE){throw '模拟响应程序编译失败'}
    Test-LocalInstaller empty check 'device=False'
    Test-LocalInstaller unauthorized check '等待 USB 调试授权'
    Test-LocalInstaller asleep check '离线设备'
    Test-LocalInstaller phone check '已忽略其他'
    Test-LocalInstaller api check 'API 29'
    Test-LocalInstaller abi check 'ARM64'
    Test-LocalInstaller wireless check 'device=False'
    Test-LocalInstaller multiple check '连接了多台'
    Test-LocalInstaller checkonly check 'device=True'
    Test-LocalInstaller replaced install '目标设备已变化' 1
    Test-LocalInstaller mismatch install '已保留原应用和存档' 1 $true
    Test-LocalInstaller space install '空间不足' 1 $true
    Test-LocalInstaller mapfail install '游戏无法载入地图' 0 $true
    Test-LocalInstaller ready install '已确认地图、OpenXR 和双手追踪' 0 $true
    [IO.File]::AppendAllText($sample,'invalid')
    Test-LocalInstaller damaged check '安装包校验失败' 1
    Write-Output "S67_INSTALLER_SIMULATED checks=$passed"
}finally{
    $resolved=Get-Item -LiteralPath $dir -Force
    if($resolved.Parent.FullName -ne $logs -or $resolved.Name -notmatch '^QA67-[0-9a-f]{32}$' -or $resolved.Attributes.HasFlag([IO.FileAttributes]::ReparsePoint)){throw '临时目录位置异常'}
    foreach($path in $app,$bridge,$sample,($sample+'.sha256'),$trace){
        if((Split-Path -Parent $path) -eq $resolved.FullName -and (Test-Path -LiteralPath $path -PathType Leaf)){Remove-Item -LiteralPath $path}
    }
    [IO.Directory]::Delete($resolved.FullName,$false)
}
