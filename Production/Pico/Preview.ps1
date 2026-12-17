#Requires -Version 7.2
# Package the actual eye renders and monitor frames from Test67 -Suite Pico -PicoShots.
[CmdletBinding()]
param([ValidatePattern('^[A-Za-z0-9_-]+$')][string]$Label='Pico')
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$root=(Get-Item -LiteralPath (Join-Path $PSScriptRoot '..\..')).FullName
$dest=Join-Path $root 'PICO'
$folder=Join-Path $dest '画面'
$inputDir=Join-Path $root 'Captures'
$logs=Join-Path $root 'Logs'
[void][IO.Directory]::CreateDirectory($folder)
foreach($dir in $dest,$folder,$inputDir,$logs){
    if((Get-Item -LiteralPath $dir).Attributes.HasFlag([IO.FileAttributes]::ReparsePoint)){throw "文件夹指向其他位置 $dir"}
}
$summary=Get-Content -LiteralPath "$logs\$Label-Suite.txt" -Raw -Encoding UTF8
$apk=(Get-FileHash -LiteralPath "$dest\67风云-PICO4Ultra.apk").Hash
$dll=(Get-FileHash -LiteralPath "$root\Windows\67风云_Data\Managed\Assembly-CSharp.dll").Hash
if(!$summary.Contains("S67_PICO_BUILD APK=$apk DLL=$dll") -or $summary -notmatch 'S67_SUITE name=Pico passed=5 failed=0 checks=\d+'){
    throw '请先用本版 APK 和 Windows 成品完成五组模拟'
}
Add-Type -AssemblyName System.Drawing
$results=@{}
foreach($map in 'Wake','Strip'){
    $file=Get-Item -LiteralPath "$logs\$Label-Pico$map.log"
    $log=Get-Content -LiteralPath $file.FullName -Raw -Encoding UTF8
    if(!$log.Contains("S67_APK_MAP $map.v67 ") -or !$log.Contains('failures=0')){throw "未验证地图 $map"}
    foreach($view in 'Eyes','Seat','Home','Deploy','Guide','Scope','Keys','Last'){
        $key=$map+'Pico'+$view
        if(!$log.Contains("PASS $key rendered ") -or
           ($view -in 'Eyes','Seat' -and !$log.Contains("PASS $key different left and right samples="))){throw "缺少渲染判定 $key"}
        $name=$key+'.png'
        $source=Get-Item -LiteralPath (Join-Path $inputDir $name)
        if($source.Attributes.HasFlag([IO.FileAttributes]::ReparsePoint) -or
           $source.LastWriteTimeUtc -gt $file.LastWriteTimeUtc.AddSeconds(5) -or
           $source.LastWriteTimeUtc -lt $file.LastWriteTimeUtc.AddMinutes(-9)){throw "请用本次生成的无损截图 $name"}
        $p=[Drawing.Image]::FromFile($source.FullName)
        try{
            $size="$($p.Width)x$($p.Height)"
            $expected=if($view -in 'Eyes','Seat'){'1864x932'}else{'1536x864'}
            if($size -ne $expected){throw "像素尺寸错误 $key $size"}
        }finally{$p.Dispose()}
        $results[$name]=(Get-FileHash -LiteralPath $source.FullName).Hash
    }
}
foreach($name in $results.Keys){
    $output=Join-Path $folder $name
    if((Test-Path -LiteralPath $output) -and (Get-Item -LiteralPath $output).Attributes.HasFlag([IO.FileAttributes]::ReparsePoint)){throw "目标异常 $output"}
    Copy-Item -LiteralPath (Join-Path $inputDir $name) -Destination $output -Force
    if((Get-FileHash -LiteralPath $output).Hash -cne $results[$name]){throw "PNG 内容不一致 $name"}
}
Copy-Item -LiteralPath "$PSScriptRoot\模拟预览.html" -Destination "$dest\模拟预览.html" -Force
Write-Output "S67_PICO_PREVIEW files=$($results.Count) stereo=4 panels=12 APK=$apk"
