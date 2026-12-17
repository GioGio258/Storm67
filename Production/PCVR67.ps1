#Requires -Version 7.2
# Build a PC OpenXR player in an isolated Unity cache. All packages come
# from the local Unity 2022 editor, with no Android plug-ins in the player.
[CmdletBinding()]
param(
    [ValidateSet('Prepare','Configure','Build','TestRuntime','Verify')][string]$Stage='Build',
    [ValidatePattern('^[a-zA-Z0-9_-]+$')][string]$Label='PC',
    [string]$Unity='C:\Program Files\Unity 2022.3.62f3c1\Editor\Unity.exe'
)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$root=(Get-Item -LiteralPath (Join-Path $PSScriptRoot '..')).FullName
$logs=Join-Path $root 'Logs'
$stageDir=Join-Path $logs 'PCVR67'
$mock=$Stage -eq 'TestRuntime'
$dest=if($mock){Join-Path $logs 'OpenXRTest67'}else{Join-Path $root 'PCVR'}
$exe=Join-Path $dest '67风云-PCVR.exe'
$data=Join-Path $dest '67风云-PCVR_Data'
function New-LocalFolder([string]$Path){
    $full=[IO.Path]::GetFullPath($Path)
    if(!$full.StartsWith($root+'\',[StringComparison]::OrdinalIgnoreCase)){throw '超出工程目录'}
    [void][IO.Directory]::CreateDirectory($full)
    if((Get-Item -LiteralPath $full).Attributes.HasFlag([IO.FileAttributes]::ReparsePoint)){throw "重定向目录 $full"}
}
function Test-DesktopPlayer {
    foreach($path in $exe,"$dest\UnityPlayer.dll","$data\Managed\Assembly-CSharp.dll","$data\Managed\Unity.InputSystem.dll",
            "$data\Managed\Unity.XR.OpenXR.dll","$data\Managed\Unity.XR.Management.dll","$data\Plugins\x86_64\UnityOpenXR.dll",
            "$data\Plugins\x86_64\openxr_loader.dll"){
        if(!(Test-Path -LiteralPath $path -PathType Leaf)){throw "未找到 $path"}
    }
    $plugins=@(Get-ChildItem -LiteralPath "$data\Plugins" -Recurse -File |ForEach-Object {$_.Name})
    if(!$mock -and ($plugins -match '(?i)mock|\.so$|openxr_pico|pxrplatform')){throw "不应在正式版启用 $plugins"}
    $feature=@(Get-ChildItem -LiteralPath "$data" -Recurse -File -Filter 'UnitySubsystemsManifest.json' |Where-Object { (Get-Content -LiteralPath $_.FullName -Raw) -match 'OpenXR' })
    if(!$feature.Count){throw '缺少 OpenXR 子系统'}
    foreach($name in 'Wake.v67','Strip.v67'){
        if((Get-FileHash -LiteralPath "$data\StreamingAssets\$name").Hash -ne (Get-FileHash -LiteralPath "$root\Assets\StreamingAssets\$name").Hash){throw "地图与源工程不同 $name"}
    }
    Write-Output "S67_PC_VERIFIED mock=$mock plugins=$($plugins -join ',') dll=$((Get-FileHash -LiteralPath "$data\Managed\Assembly-CSharp.dll").Hash)"
}
if($Stage -eq 'Verify'){Test-DesktopPlayer;return}
foreach($dir in $logs,$stageDir,$dest){New-LocalFolder $dir}
if(Get-Process -Name '67风云-PCVR' -ErrorAction SilentlyContinue|Where-Object Path -EQ $exe){throw "请先退出 $exe"}
$lock=Join-Path $stageDir 'Temp\UnityLockfile'
if(Test-Path -LiteralPath $lock){
    try{$h=[IO.File]::Open($lock,'Open','Read','None');$h.Dispose()}catch{throw 'PC VR 构建正在运行'}
}
foreach($sub in 'Packages','Assets','ProjectSettings'){New-LocalFolder "$stageDir\$sub"}
foreach($sub in 'Assets','ProjectSettings'){
    $src=Join-Path $root $sub
    foreach($file in Get-ChildItem -LiteralPath $src -Recurse -File){
        $rel=[IO.Path]::GetRelativePath($src,$file.FullName)
        if($rel.StartsWith('..') -or $file.Attributes.HasFlag([IO.FileAttributes]::ReparsePoint)){throw "文件超出目录 $rel"}
        $to=Join-Path "$stageDir\$sub" $rel
        if((Test-Path -LiteralPath $to) -and ($sub -eq 'ProjectSettings' -or
             ($file.Length -eq (Get-Item -LiteralPath $to).Length -and $file.LastWriteTimeUtc -eq (Get-Item -LiteralPath $to).LastWriteTimeUtc))){continue}
        [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($to))
        Copy-Item -LiteralPath $file.FullName -Destination $to -Force
    }
}
$editor=(Get-Item -LiteralPath $Unity).Directory.FullName
$cache=Join-Path $editor 'Data\Resources\PackageManager\Editor'
$settings=Join-Path $stageDir 'ProjectSettings\ProjectSettings.asset'
$txt=[IO.File]::ReadAllText($settings) -replace 'activeInputHandler: [0-9]','activeInputHandler: 2'
[IO.File]::WriteAllText($settings,$txt)
$packages=Get-Content -LiteralPath "$root\Packages\manifest.json" -Raw|ConvertFrom-Json -AsHashtable
foreach($name in 'subsystems','xr','vr','uielements','ui','animation','director'){
    if(Test-Path -LiteralPath "$editor\Data\Resources\PackageManager\BuiltInPackages\com.unity.modules.$name\package.json"){$packages.dependencies["com.unity.modules.$name"]='1.0.0'}
}
$packages.dependencies['com.unity.ugui']='1.0.0'
foreach($item in 'com.unity.test-framework-1.1.33','com.unity.ext.nunit-1.0.6','com.unity.xr.openxr-1.14.3','com.unity.xr.management-4.4.0','com.unity.xr.core-utils-2.5.2','com.unity.xr.legacyinputhelpers-2.1.12','com.unity.inputsystem-1.14.0','com.unity.mathematics-1.2.6','com.unity.nuget.newtonsoft-json-3.2.1'){
    $key=$item -replace '-\d+\.\d+\.\d+$',''
    $dir=Join-Path "$stageDir\Packages" $key
    if(!(Test-Path -LiteralPath "$dir\package.json")){
        New-LocalFolder $dir
        & tar.exe -xf "$cache\$item.tgz" -C $dir --strip-components 1
        if($LASTEXITCODE){throw "请检查 Unity 安装，缺少内置包 $item"}
    }
}
# Embedded packages expose their test assemblies to the editor. Keep sample
# interaction features out of the serialized player settings.
$openPackage=Join-Path $stageDir 'Packages\com.unity.xr.openxr'
$testSources=Join-Path $openPackage 'Tests'
if((Test-Path -LiteralPath $testSources -PathType Container) -and (Get-ChildItem -LiteralPath $testSources -Force|Select-Object -First 1)){
    $item=Get-Item -LiteralPath $testSources
    if($item.FullName -ne "$root\Logs\PCVR67\Packages\com.unity.xr.openxr\Tests" -or
       $item.Attributes.HasFlag([IO.FileAttributes]::ReparsePoint) -or (Test-Path -LiteralPath "$openPackage\Tests~")){throw '检查 OpenXR 编译缓存'}
    Rename-Item -LiteralPath $item.FullName -NewName 'Tests~'
}
[IO.File]::WriteAllText("$stageDir\Packages\manifest.json",($packages|ConvertTo-Json -Depth 5))
Copy-Item -LiteralPath "$PSScriptRoot\PCVR\StormDesktopBuild.cs" -Destination "$stageDir\Assets\Editor\StormDesktopBuild.cs" -Force
foreach($f in Get-ChildItem -LiteralPath "$PSScriptRoot\PCVR" -Filter '*.cs' -File){
    if($f.Name -ne 'StormDesktopBuild.cs'){Copy-Item -LiteralPath $f.FullName -Destination "$stageDir\Assets\Scripts\$($f.Name)" -Force}
}
Write-Output "S67_PC_STAGE $stageDir"
if($Stage -eq 'Prepare'){return}
$log=Join-Path $logs "$Label-$Stage.log"
$env:STORM_PC_EXE=$exe
$argsLine='-batchmode -nographics -quit -buildTarget Win64 -projectPath "'+$stageDir+'" -executeMethod StormDesktopBuild.'+$Stage+' -logFile "'+$log+'"'
$job=Start-Process -FilePath $Unity -ArgumentList $argsLine -WorkingDirectory $stageDir -WindowStyle Hidden -PassThru
if(!$job.WaitForExit(1800000)){throw "PC VR 编译仍在进行 $log"}
$marker=if($Stage -eq 'Configure'){'^S67_PC_READY'}else{'^S67_PC_OK'}
$issues='^Shader error|^NullReferenceException|: error CS[0-9]|^BuildFailedException|^Unhandled Exception|^Exception:|Aborting batchmode'
Select-String -LiteralPath $log -Pattern ($issues+'|^S67_PC_|^Assets.*warning CS')|ForEach-Object {$_.Line}|Select-Object -Last 22
if($job.ExitCode -or !(Select-String -LiteralPath $log -Pattern $marker -Quiet) -or (Select-String -LiteralPath $log -Pattern $issues -Quiet)){throw "编译未通过 $log"}
if($Stage -ne 'Configure'){Test-DesktopPlayer}
