#Requires -Version 7.2
# Keep Android-only packages/settings out of the Windows editor and its cache.
[CmdletBinding()]
param(
 [ValidateSet('Prepare','Configure','Build','Installer','Verify','Check','TestPackage','Publish','Devices','Install')][string]$Stage='Build',
 [string]$Unity='C:\Program Files\Unity 2022.3.62f3c1\Editor\Unity.exe',
 [string]$Sdk='C:\Program Files (x86)\Android\android-sdk',
 [string]$Ndk='',
 [string]$Jdk='',
 [string]$Serial='',
 [ValidatePattern('^[A-Za-z0-9_-]+$')][string]$Label='Pico'
)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$root=(Get-Item -LiteralPath (Join-Path $PSScriptRoot '..')).FullName
$logs=Join-Path $root 'Logs'
$stageDir=Join-Path $logs 'Android67'
$tools=Join-Path $logs 'PicoSDK'
$release=Join-Path $root 'PICO'
$editor=(Get-Item -LiteralPath $Unity).Directory.FullName
$cache=Join-Path $editor 'Data\Resources\PackageManager\Editor'
$out=Join-Path $release '67风云-PICO4Ultra.apk'
$pending=Join-Path $logs 'Storm67-PICO.apk'
$null=New-Item -ItemType Directory -Force -Path $logs,$tools
function Confirm-StormFolder([string]$Folder){
 if((Get-Item -LiteralPath $Folder).Attributes.HasFlag([IO.FileAttributes]::ReparsePoint)){throw "目录指向其他位置 $Folder"}
}
Confirm-StormFolder $logs
Confirm-StormFolder $tools
$helper=Join-Path $release '安装到PICO.exe'
function New-StormInstaller {
    $icon=Join-Path $logs 'StormInstaller.ico'
    $png=[IO.File]::ReadAllBytes((Join-Path $root 'Assets\StormIcon.png'))
    $writer=[IO.BinaryWriter]::new([IO.File]::Create($icon))
    try{
        $writer.Write([byte[]](0,0,1,0,1,0,128,128,0,0,1,0,32,0))
        $writer.Write([int]$png.Length);$writer.Write([int]22);$writer.Write($png)
    }finally{$writer.Dispose()}
    $compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    Confirm-StormFolder $release
    & $compiler /nologo /target:winexe /optimize+ /platform:anycpu /codepage:65001 /r:System.Drawing.dll /r:System.Windows.Forms.dll "/win32icon:$icon" "/out:$helper" "$PSScriptRoot\Pico\HeadsetInstaller.cs"
    if($LASTEXITCODE){throw '无法编译 PICO 安装助手'}
    Write-Output "S67_INSTALLER_READY $helper"
}
function Invoke-StormInstaller([string]$Operation){
    if(!(Test-Path -LiteralPath $helper -PathType Leaf)){New-StormInstaller}
    $job=[Diagnostics.ProcessStartInfo]::new($helper)
    $job.WindowStyle='Hidden';$job.UseShellExecute=$false;$job.CreateNoWindow=$true
    $job.RedirectStandardOutput=$true;$job.RedirectStandardError=$true
    $job.StandardOutputEncoding=[Text.Encoding]::UTF8;$job.StandardErrorEncoding=[Text.Encoding]::UTF8
    foreach($part in "--$Operation",'--adb',"$Sdk\platform-tools\adb.exe"){$job.ArgumentList.Add($part)}
    if($Serial){$job.ArgumentList.Add('--serial');$job.ArgumentList.Add($Serial)}
    $proc=[Diagnostics.Process]::Start($job)
    $stdout=$proc.StandardOutput.ReadToEndAsync()
    $stderr=$proc.StandardError.ReadToEndAsync()
    if(!$proc.WaitForExit(720000)){throw '等待安装器超时，请在头显内检查连接'}
    Write-Output $stdout.Result
    if($proc.ExitCode){throw $stderr.Result}
}
if($Stage -eq 'Installer'){New-StormInstaller;return}
if($Stage -in 'Install','Devices','Check'){Invoke-StormInstaller $Stage.ToLowerInvariant();return}
function Get-StormDependency([string]$Link,[string]$Name,[string]$Digest){
 $path=Join-Path $tools $Name
 if(!(Test-Path -LiteralPath $path)){
    & curl.exe -fsSL --connect-timeout 20 --max-time 900 --retry 2 -o ($path+'.part') $Link
    if($LASTEXITCODE -ne 0){throw "请将 $Name 下载到 $tools"}
    if((Get-FileHash -LiteralPath ($path+'.part')).Hash -ne $Digest){throw "下载校验失败 $Name"}
    Move-Item -LiteralPath ($path+'.part') -Destination $path
 }elseif((Get-FileHash -LiteralPath $path).Hash -ne $Digest){throw "本地文件校验失败 $Name"}
 return $path
}
function Set-StormEnvironment {
 if(!$Jdk){
    $Jdk=Join-Path $tools 'JDK11\zulu11.92.201-ca-jdk11.0.33.1-win_x64'
    if(!(Test-Path -LiteralPath "$Jdk\bin\javac.exe")){
        $jdkZip=Get-StormDependency 'https://cdn.azul.com/zulu/bin/zulu11.92.201-ca-jdk11.0.33.1-win_x64.zip' 'JDK11.zip' '0d31b8bee79e662ba51093a1adf1fe8f5ffe80cfb47e7a81cb4b938653dda302'
        [IO.Compression.ZipFile]::ExtractToDirectory($jdkZip,(Join-Path $tools 'JDK11'),$true)
    }
 }
 if(!$Ndk){
    $Ndk=Join-Path $tools 'android-ndk-r23b'
    if(!(Test-Path -LiteralPath "$Ndk\ndk-build.cmd")){
        $bundle=Get-StormDependency 'https://dl.google.com/android/repository/android-ndk-r23b-windows.zip' 'ndk23b.zip' '36270F8B2CFDD940F410BD8FFE6CE86FFAA8E87FF1C4FD4A8BE5130268357778'
        & tar.exe -xf $bundle -C $tools
        if($LASTEXITCODE){throw 'NDK r23b 解压失败'}
    }
 }
 foreach($file in "$Jdk\bin\javac.exe","$Sdk\platforms\android-35\android.jar","$Ndk\ndk-build.cmd","$editor\Data\PlaybackEngines\AndroidPlayer\Tools\gradle\lib\gradle-launcher-7.5.1.jar"){
    if(!(Test-Path -LiteralPath $file -PathType Leaf)){throw "缺少工具 $file"}
 }
 if(!(Test-Path -LiteralPath "$Sdk\cmdline-tools\latest\bin\sdkmanager.bat")){
    # Unity 2022 checks the latest/ layout. Mirror the installed VS toolchain without editing it.
    $mirror=Join-Path $tools 'Android'
    [void][IO.Directory]::CreateDirectory($mirror)
    Confirm-StormFolder $mirror
    foreach($dir in 'build-tools\35.0.0','platforms\android-35','platform-tools'){
        $target=Join-Path $mirror $dir
        if(!(Test-Path -LiteralPath $target)){
            [void][IO.Directory]::CreateDirectory((Split-Path -Parent $target))
            Copy-Item -LiteralPath "$Sdk\$dir" -Destination $target -Recurse
        }
    }
    $cli=Join-Path $mirror 'cmdline-tools\latest'
    if(!(Test-Path -LiteralPath "$cli\bin\sdkmanager.bat")){
        $bundle=Get-StormDependency 'https://dl.google.com/android/repository/commandlinetools-win-8092744_latest.zip' 'cli6.zip' '5DE99ED67CB2E30FE443BAF8B282D1B0B6247D0C25C6D888A7E8657B3B35C281'
        [void][IO.Directory]::CreateDirectory($cli)
        & tar.exe -xf $bundle -C $cli --strip-components 1
        if($LASTEXITCODE){throw 'Android 命令行工具解压失败'}
    }
    $Sdk=$mirror
 }
 $env:STORM_SDK=$Sdk;$env:STORM_NDK=$Ndk;$env:STORM_JDK=$Jdk
 $env:JAVA_HOME=$Jdk;$env:ANDROID_SDK_ROOT=$Sdk;$env:ANDROID_HOME=$Sdk;$env:ANDROID_NDK_ROOT=$Ndk
 $env:STORM_APK=$pending
}
function Copy-StormProject {
 $null=New-Item -ItemType Directory -Force -Path $stageDir
 Confirm-StormFolder $stageDir
 $lock=Join-Path $stageDir 'Temp\UnityLockfile'
 if(Test-Path -LiteralPath $lock){
    try{$handle=[IO.File]::Open($lock,'Open','Read','None');$handle.Dispose()}
    catch{throw "Unity 正在使用安卓构建目录 $stageDir"}
 }
 $null=New-Item -ItemType Directory -Force -Path "$stageDir\Packages","$stageDir\ProjectSettings","$stageDir\Assets"
 foreach($sub in 'Assets','ProjectSettings'){
    $src=Join-Path $root $sub
    $dst=Join-Path $stageDir $sub
    foreach($file in Get-ChildItem -LiteralPath $src -File -Recurse -Force){
        $rel=[IO.Path]::GetRelativePath($src,$file.FullName)
        $to=Join-Path $dst $rel
        if($sub -eq 'ProjectSettings' -and (Test-Path -LiteralPath $to)){continue}
        if((Test-Path -LiteralPath $to) -and ((Get-Item -LiteralPath $to).LastWriteTimeUtc -eq $file.LastWriteTimeUtc) -and ((Get-Item -LiteralPath $to).Length -eq $file.Length)){continue}
        [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($to))
        Copy-Item -LiteralPath $file.FullName -Destination $to -Force
    }
 }
 $settings="$stageDir\ProjectSettings\ProjectSettings.asset"
 $text=Get-Content -LiteralPath $settings -Raw -Encoding UTF8
 $text=$text -replace 'activeInputHandler: [0-9]','activeInputHandler: 1'
 $text=$text -replace 'AndroidTargetArchitectures: [0-9]+','AndroidTargetArchitectures: 2'
 [IO.File]::WriteAllText($settings,$text)
 Copy-Item -LiteralPath "$PSScriptRoot\Pico\StormPicoBuild.cs" -Destination "$stageDir\Assets\Editor\StormPicoBuild.cs" -Force
 $obsolete=Join-Path $stageDir 'Assets\Resources\MapHashes67.txt'
 if(Test-Path -LiteralPath $obsolete){
    $item=Get-Item -LiteralPath $obsolete
    if($item.FullName -ne "$stageDir\Assets\Resources\MapHashes67.txt" -or $item.Length -gt 240){throw '构建校验文件异常'}
    Move-Item -LiteralPath $item.FullName -Destination (Join-Path $tools 'MapHashes67.txt')
 }
 foreach($font in 'Storm67SCBook.ttf','Storm67SCBold.ttf'){
    Copy-Item -LiteralPath "$PSScriptRoot\Pico\$font" -Destination "$stageDir\Assets\Resources\$font" -Force
 }
 Copy-Item -LiteralPath "$PSScriptRoot\Pico\OFL.txt" -Destination "$stageDir\Assets\StreamingAssets\OFL.txt" -Force
 $manifest=Get-Content -LiteralPath "$root\Packages\manifest.json" -Raw|ConvertFrom-Json -AsHashtable
 foreach($name in 'subsystems','xr','vr','androidjni','uielements','ui','animation','director'){
    if(Test-Path -LiteralPath "$editor\Data\Resources\PackageManager\BuiltInPackages\com.unity.modules.$name\package.json"){$manifest.dependencies["com.unity.modules.$name"]='1.0.0'}
 }
 $manifest.dependencies['com.unity.ugui']='1.0.0'
 foreach($item in 'com.unity.test-framework-1.1.33','com.unity.ext.nunit-1.0.6','com.unity.xr.openxr-1.14.3','com.unity.xr.management-4.4.0','com.unity.xr.core-utils-2.5.2','com.unity.xr.legacyinputhelpers-2.1.12','com.unity.inputsystem-1.14.0','com.unity.mathematics-1.2.6','com.unity.nuget.newtonsoft-json-3.2.1'){
    $key=$item -replace '-\d+\.\d+\.\d+$',''
    $folder=Join-Path "$stageDir\Packages" $key
    if(!(Test-Path -LiteralPath "$folder\package.json")){
        [void][IO.Directory]::CreateDirectory($folder)
        & tar.exe -xf "$cache\$item.tgz" -C $folder --strip-components 1
        if($LASTEXITCODE -ne 0){throw "缺少 Unity 包 $item"}
    }
 }
 $pico=Join-Path "$stageDir\Packages" 'com.unity.xr.openxr.picoxr'
 if(!(Test-Path -LiteralPath "$pico\package.json")){
    $zip=Get-StormDependency 'https://codeload.github.com/Pico-Developer/PICO-Unity-OpenXR-SDK/zip/refs/tags/release_1.4.0' 'PICO-OpenXR-1.4.0.zip' 'A1DAB9EC4CF69E4934ACE0B3F2194CFE7E7220374CE5148C728FF242B0086F6A'
    [void][IO.Directory]::CreateDirectory($pico)
    # Offline game. Only OpenXR runtime and editor packages are needed, not the
    # enterprise capture plug-ins or the PICO account / payment platform.
    & tar.exe -xf $zip -C $pico --strip-components 1 --exclude '*/Enterprise' --exclude '*/Enterprise.meta' --exclude '*/Platform' --exclude '*/Platform.meta'
    if($LASTEXITCODE -ne 0){throw 'PICO OpenXR 解压失败'}
 }
 Confirm-StormFolder $pico
 foreach($leaf in 'Platform','Platform.meta','Enterprise','Enterprise.meta'){
    $entry=Join-Path $pico $leaf
    if(Test-Path -LiteralPath $entry){
        $sourcePath=(Get-Item -LiteralPath $entry).FullName
        $target=[IO.Path]::GetFullPath((Join-Path $tools ('unused-'+$leaf)))
        if(!$sourcePath.StartsWith($stageDir+'\Packages\com.unity.xr.openxr.picoxr\', [StringComparison]::OrdinalIgnoreCase) -or
           !$target.StartsWith($tools+'\unused-', [StringComparison]::OrdinalIgnoreCase) -or
           (Test-Path -LiteralPath $target)){throw "请检查构建缓存 $sourcePath"}
        Move-Item -LiteralPath $sourcePath -Destination $target
    }
 }
 [IO.File]::WriteAllText("$stageDir\Packages\manifest.json",($manifest|ConvertTo-Json -Depth 5))
 Write-Output "S67_ANDROID_STAGE $stageDir"
}
function Test-StormAPK([string]$File){
    if(!(Test-Path -LiteralPath $File -PathType Leaf)){throw "安装包不存在 $File"}
    $bin=Join-Path $Sdk 'build-tools\35.0.0'
    if(!$Jdk){$Jdk=Join-Path $tools 'JDK11\zulu11.92.201-ca-jdk11.0.33.1-win_x64'}
    $env:JAVA_HOME=$Jdk
    $badging=(& "$bin\aapt.exe" dump badging $File) -join [Environment]::NewLine
    if($LASTEXITCODE){throw 'aapt 读取 APK 失败'}
    foreach($field in "package: name='com.blockworld.storm67.pico'","versionCode='110'","versionName='0.11.0'",
       "sdkVersion:'29'","targetSdkVersion:'35'","native-code: 'arm64-v8a'","com.unity3d.player.UnityPlayerActivity","android.hardware.vulkan.version"){
        if(!$badging.Contains($field)){throw "APK 清单缺失 $field"}
    }
    if($badging -match "(?m)^uses-permission(?:-sdk-\d+)?: name='([^']+)'"){throw ('离线版含有未预期权限 '+$Matches[1])}
    $tree=(& "$bin\aapt.exe" dump xmltree $File AndroidManifest.xml) -join [Environment]::NewLine
    if($LASTEXITCODE -or $tree -notmatch '(?s)pvr\.app\.type.{1,180}?"vr"' -or !$tree.Contains('Unity OpenXR 1.4.1') -or !$tree.Contains('android.hardware.vr.headtracking')){throw '未找到 PICO VR 或头部追踪标识'}
    $zip=[IO.Compression.ZipFile]::OpenRead($File)
    try{
        foreach($so in 'libunity','libil2cpp','libopenxr_loader','libopenxr_pico','libUnityOpenXR'){
            if(!$zip.GetEntry("lib/arm64-v8a/$so.so")){throw "缺少 $so"}
        }
        if(!$zip.GetEntry('assets/bin/Data/UnitySubsystems/UnityOpenXR/UnitySubsystemsManifest.json')){throw 'OpenXR 子系统缺失'}
        foreach($fileEntry in $zip.Entries){
            if($fileEntry.FullName -match '^lib/(?!arm64-v8a/)|libPICO_TOBAPI|libpvrcapturelib|libCameraRenderingPlugin|libpxrplatformloader'){throw "含有非目标平台或非必要组件 $($fileEntry.FullName)"}
        }
        foreach($name in 'Strip.v67','Wake.v67','OFL.txt'){
            $entry=$zip.GetEntry('assets/'+$name)
            if(!$entry){throw "安装包资源缺失 $name"}
            $local=if($name -eq 'OFL.txt'){Join-Path $PSScriptRoot 'Pico\OFL.txt'}else{Join-Path $root "Assets\StreamingAssets\$name"}
            $stream=$entry.Open()
            try{$digest=(Get-FileHash -Algorithm SHA256 -InputStream $stream).Hash}finally{$stream.Dispose()}
            if($digest -ne (Get-FileHash -LiteralPath $local).Hash){throw "安装包资源与当前版本不一致 $name"}
            Write-Output "S67_APK_CONTENT $name $($entry.Length) $digest"
        }
    }finally{$zip.Dispose()}
    $signature=(& "$bin\apksigner.bat" verify --verbose --print-certs $File) -join [Environment]::NewLine
    if($LASTEXITCODE -ne 0 -or $signature -notmatch 'v2 .*: true'){throw "APK 签名不正确 $signature"}
    & "$bin\zipalign.exe" -c 4 $File
    if($LASTEXITCODE){throw 'APK 对齐检查未通过'}
    $hash=(Get-FileHash -Algorithm SHA256 -LiteralPath $File).Hash
    Write-Output "S67_ANDROID_VERIFIED arm64-v8a PICO OpenXR 1.4.1 Vulkan IL2CPP v2 min=29 target=35 permissions=0 bytes=$((Get-Item -LiteralPath $File).Length) SHA256=$hash"
}
function Publish-StormAPK {
    Test-StormAPK $pending
    Confirm-StormFolder $release
    $hash=(Get-FileHash -LiteralPath $pending).Hash
    [IO.File]::Move($pending,$out,$true)
    [IO.File]::WriteAllText(($out+'.sha256'),$hash+'  '+[IO.Path]::GetFileName($out)+[Environment]::NewLine,[Text.UTF8Encoding]::new($false))
    if((Get-FileHash -LiteralPath $out).Hash -ne $hash){throw '安装包写入失败'}
    New-StormInstaller
    Write-Output "S67_APK_PUBLISHED $out"
}
if($Stage -eq 'Publish'){
    $previous=Join-Path $logs "$Label-Build.log"
    if(!(Test-Path -LiteralPath $previous) -or !(Test-Path -LiteralPath $pending) -or
       !(Select-String -LiteralPath $previous -Pattern '^S67_APK_OK ' -Quiet) -or
       (Select-String -LiteralPath $previous -Pattern '^Shader error|^NullReferenceException|: error CS[0-9]|^BuildFailedException|^Unhandled Exception' -Quiet) -or
       (Get-Item -LiteralPath $pending).LastWriteTimeUtc -gt (Get-Item -LiteralPath $previous).LastWriteTimeUtc){
        throw '请先使用同一 Label 执行完整构建并解决编译错误'
    }
    Publish-StormAPK;return
}
if($Stage -eq 'Verify'){
    # Windows aapt can misread a non-ASCII filename. Inspect a byte-identical
    # disposable copy and validate the checksum distributed with the installer.
    $expected=((Get-Content -LiteralPath ($out+'.sha256') -Raw).Trim() -split '\s+')[0]
    if($expected -ne (Get-FileHash -LiteralPath $out).Hash){throw 'PICO 发布包校验失败'}
    $sample=Join-Path $logs ("Storm67-verify-"+[Guid]::NewGuid().ToString('N')+".apk")
    [IO.File]::Copy($out,$sample,$false)
    try{
        if((Get-FileHash -LiteralPath $sample).Hash -ne $expected){throw '校验临时包写入失败'}
        Test-StormAPK $sample
    }finally{Remove-Item -LiteralPath $sample}
    return
}
if($Stage -eq 'TestPackage'){Test-StormAPK $pending;return}

if($Stage -in 'Prepare','Configure','Build'){
 Set-StormEnvironment
 Copy-StormProject
 if($Stage -eq 'Prepare'){return}
 $log=Join-Path $logs "$Label-$Stage.log"
 $line='-batchmode -quit -nographics -buildTarget Android -projectPath "'+$stageDir+'" -executeMethod StormPicoBuild.'+$Stage+' -logFile "'+$log+'"'
 $process=Start-Process -FilePath $Unity -ArgumentList $line -WindowStyle Hidden -PassThru -WorkingDirectory $stageDir
 if(!$process.WaitForExit(2700000)){throw "安卓构建仍在运行 $log"}
 $ok=if($Stage -eq 'Build'){'S67_APK_OK'}else{'S67_ANDROID_READY'}
 Select-String -LiteralPath $log -Pattern 'error CS|S67_XR_|S67_ANDROID_READY|S67_APK_OK|Build failed|^Exception|Shader error|Aborting batchmode|BuildFailedException' |ForEach-Object {$_.Line}|Select-Object -Last 22
 if($process.ExitCode -ne 0 -or !(Select-String -LiteralPath $log -Pattern $ok -Quiet) -or
    (Select-String -LiteralPath $log -Pattern '^Shader error|^NullReferenceException|: error CS[0-9]|^BuildFailedException|^Unhandled Exception' -Quiet)){
    throw "构建未通过，请查看 $log"
 }
 if($Stage -eq 'Build'){Publish-StormAPK}
}
