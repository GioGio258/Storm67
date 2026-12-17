#Requires -Version 7.2
# Publish tested GPU images only. Keep the tutorial independent of the headset.
[CmdletBinding()]
param([ValidatePattern('^[A-Za-z0-9_-]+$')][string]$Label='PC')
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$root=(Get-Item -LiteralPath (Join-Path $PSScriptRoot '..\..')).FullName
$dest=Join-Path $root 'PCVR'
$logs=Join-Path $root 'Logs'
$folder=Join-Path $dest '画面'
$mock=Join-Path $logs 'OpenXRTest67'
[void][IO.Directory]::CreateDirectory($folder)
foreach($dir in $dest,$logs,$mock,$folder,"$root\Captures","$logs\Captures"){
    if((Get-Item -LiteralPath $dir).Attributes.HasFlag([IO.FileAttributes]::ReparsePoint)){throw "目录异常 $dir"}
}
foreach($suite in 'Player','Runtime'){
    $base=if($suite -eq 'Player'){$dest}else{$mock}
    $dll=(Get-FileHash -LiteralPath "$base\67风云-PCVR_Data\Managed\Assembly-CSharp.dll").Hash
    $summary=Get-Content -LiteralPath "$logs\$Label-$suite.txt" -Raw -Encoding utf8
    $cases=if($suite -eq 'Player'){8}else{2}
    if(!$summary.Contains("S67_PC_BUILD $suite DLL=$dll") -or !$summary.Contains("S67_PC_SUITE name=$suite passed=$cases failed=0")){
        throw "请先对同一版本运行 PCVRTest67.ps1 -Suite $suite -Shots -Label $Label"
    }
    if($suite -eq 'Player'){$playerHash=$dll}
    foreach($map in 'Wake','Strip'){
        $mapName="67风云-PCVR_Data\StreamingAssets\$map.v67"
        if((Get-FileHash -LiteralPath "$base\$mapName").Hash -ne (Get-FileHash -LiteralPath "$root\Assets\StreamingAssets\$map.v67").Hash){throw "请重新生成 $suite $map"}
    }
}
Add-Type -AssemblyName System.Drawing
$verified=[ordered]@{}
function Test-Frame([string]$Name,[string]$Case,[string]$Marker,[string]$Size){
    $where=if($Case.StartsWith('Open')){$logs}else{$root}
    $file=Get-Item -LiteralPath "$where\Captures\$Name.png"
    $log=Get-Item -LiteralPath "$logs\$Label-$Case.log"
    $report=Get-Content -LiteralPath $log.FullName -Raw -Encoding utf8
    if(!$report.Contains($Marker) -or $file.Attributes.HasFlag([IO.FileAttributes]::ReparsePoint) -or
       $file.LastWriteTimeUtc -lt $log.LastWriteTimeUtc.AddMinutes(-5) -or
       $file.LastWriteTimeUtc -gt $log.LastWriteTimeUtc.AddSeconds(4)){throw "不是本次已验证的截图 $Name"}
    $png=[Drawing.Image]::FromFile($file.FullName)
    try{
        $wh="$($png.Width)x$($png.Height)"
        if($wh -ne $Size){throw "图片尺寸异常 $Name $wh"}
    }finally{$png.Dispose()}
    $verified[$file.Name]=$file.FullName
}
Test-Frame 'PcGate' 'Gate' 'S67_PC_GATE_OK' '1440x810'
foreach($map in 'Wake','Strip'){
    $log=Get-Content -LiteralPath "$logs\$Label-Open$map.log" -Raw -Encoding utf8
    foreach($view in 'Eyes','Lobby'){
        $name=$map+'Open'+$view
        if(!$log.Contains("PASS OpenXR two rendered layers $name ")){throw "未通过双眼渲染 $name"}
        $layout=[regex]::Match($log,"S67_PC_TEXTURE $name (\d+)x(\d+) depth=2")
        if(!$layout.Success){throw "未取得双眼分辨率 $name"}
        $screen="$([int]$layout.Groups[1].Value*2)x$($layout.Groups[2].Value)"
        Test-Frame $name "Open$map" "PASS OpenXR images differ $name " $screen
    }
    foreach($view in 'Seat','Deploy','Guide','Scope','Keys','Last'){
        $name=$map+'Pico'+$view
        $marker=if($view -eq 'Seat'){"PASS $name different left and right samples="}else{"PASS $name rendered "}
        $size=if($view -eq 'Seat'){'1864x932'}else{'1536x864'}
        Test-Frame $name "Pico$map" $marker $size
    }
}
foreach($name in $verified.Keys){
    $out=Join-Path $folder $name
    if((Test-Path -LiteralPath $out) -and (Get-Item -LiteralPath $out).Attributes.HasFlag([IO.FileAttributes]::ReparsePoint)){throw "目标异常 $out"}
    Copy-Item -LiteralPath $verified[$name] -Destination $out -Force
    if((Get-FileHash -LiteralPath $out).Hash -ne (Get-FileHash -LiteralPath $verified[$name]).Hash){throw $name}
}
$page=[IO.File]::ReadAllText("$PSScriptRoot\模拟预览.html").Replace('BUILD_SHA256',$playerHash)
[IO.File]::WriteAllText("$dest\模拟预览.html",$page,[Text.UTF8Encoding]::new($false))
Copy-Item -LiteralPath "$PSScriptRoot\串流说明.txt" -Destination "$dest\串流说明.txt" -Force
Write-Output "S67_PC_PREVIEW files=$($verified.Count) stereo=6 panels=10 gate=1 DLL=$playerHash"
