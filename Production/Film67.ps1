#Requires -Version 7.2
[CmdletBinding()]
param(
    [ValidateSet('Record','Cut','Verify')][string]$Stage='Record',
    [switch]$KeepFrames,
    [string]$Blender='C:\Program Files\Blender Foundation\Blender 5.2\blender.exe'
)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$root=(Get-Item -LiteralPath (Join-Path $PSScriptRoot '..')).FullName
$exe=Join-Path $root 'Windows\67风云.exe'
$logs=Join-Path $root 'Logs'
$inputs=Join-Path $root 'Production\Take67'
$null=New-Item -ItemType Directory -Force -Path $logs, (Join-Path $root 'Captures')
$cut=Join-Path $root 'Art\Cut67.py'
if(!(Test-Path -LiteralPath $Blender -PathType Leaf)){throw "请指定 Blender 路径 $Blender"}
function Invoke-Storm67Video([string]$Name,[string[]]$Extra) {
    $out=Join-Path $logs "$Name.log"
    & $Blender --background --factory-startup --disable-autoexec --python-exit-code 1 --python $cut @Extra *> $out
    if($LASTEXITCODE -ne 0){ Get-Content -LiteralPath $out -Tail 10; throw "Blender 失败 $out" }
    Select-String -LiteralPath $out -Pattern '^S67_' | ForEach-Object {$_.Line}
}
if($Stage -eq 'Record'){
    foreach($p in $root,$PSScriptRoot){
        if((Get-Item -LiteralPath $p -Force).Attributes.HasFlag([IO.FileAttributes]::ReparsePoint)){throw "采集目录不能重定向 $p"}
    }
    $null=New-Item -ItemType Directory -Force -Path $inputs
    $dir=Get-Item -LiteralPath $inputs -Force
    if($dir.FullName -ne [IO.Path]::GetFullPath((Join-Path $PSScriptRoot 'Take67')) -or $dir.Attributes.HasFlag([IO.FileAttributes]::ReparsePoint)){throw '采集工作路径异常'}
    $names=@(0..1799|ForEach-Object{$_.ToString('0000')+'.jpg'})+@('Wake.wav','Strip.wav')
    foreach($leaf in $names){
        $file=Join-Path $dir.FullName $leaf
        if((Test-Path -LiteralPath $file) -and (Get-Item -LiteralPath $file -Force).Attributes.HasFlag([IO.FileAttributes]::ReparsePoint)){throw $leaf}
    }
    $started=[DateTime]::UtcNow.AddSeconds(-1)
    foreach($map in 'Wake','Strip'){
        $out=Join-Path $logs "Reel-$map.log"
        $choice=if($map -eq 'Strip'){'-strip'}else{''}
        $arguments='-s67-film -full -fine '+$choice+' -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -force-d3d11 -logFile "'+$out+'"'
        $p=Start-Process -FilePath $exe -WorkingDirectory $root -ArgumentList $arguments -WindowStyle Hidden -PassThru
        if(!$p.WaitForExit(480000)){throw "采集超时，请检查 $out 和后台进程 $($p.Id)"}
        $report=Get-Content -LiteralPath $out -Raw
        if($p.ExitCode -ne 0 -or $report -notmatch 'S67_DONE checks=\d+ failures=0\b' -or
           $report -notmatch '1920x1080 frames=900 seconds=30' -or $report -match '(?m)^FAIL |Exception|Shader error'){
            throw "采集不完整 $map，请检查 $out"
        }
        Select-String -LiteralPath $out -Pattern '^S67_TAKE|^S67_DONE|^S67_CROWD|^S67_MASONRY|^S67_CONVOY|^S67_TRACK' | ForEach-Object {$_.Line}
    }
}
if($Stage -ne 'Verify'){Invoke-Storm67Video 'Reel-Cut' @()}
Invoke-Storm67Video 'Reel-Verification' @('--','--verify')
# Only discard this run's numbered intermediates after Blender decodes the final file.
if($Stage -eq 'Record' -and !$KeepFrames){
    $result=Get-Item -LiteralPath (Join-Path $root '67风云-实机演示.mp4')
    if($result.LastWriteTimeUtc -lt $started -or $result.Length -lt 1MB -or !(Select-String -Quiet -LiteralPath (Join-Path $logs 'Reel-Verification.log') -Pattern '^S67_REEL_VERIFIED ')){throw '成片校验不完整，保留采集帧'}
    $files=@(foreach($name in $names){
        $frame=Get-Item -LiteralPath (Join-Path $inputs $name) -Force
        if($frame.PSIsContainer -or $frame.DirectoryName -ne $dir.FullName -or $frame.Attributes.HasFlag([IO.FileAttributes]::ReparsePoint) -or
           $frame.LastWriteTimeUtc -lt $started -or $frame.Length -lt 10000){throw "保留采集帧，发现来源异常 $name"}
        $frame
    })
    if($files.Count -ne 1802){throw '采集内容不完整'}
    foreach($frame in $files){Remove-Item -LiteralPath $frame.FullName -ErrorAction Stop}
    Write-Output "S67_TAKE_CLEAN files=$($files.Count) bytes=$(($files|Measure-Object Length -Sum).Sum)"
}
