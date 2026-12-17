#Requires -Version 7.2
[CmdletBinding()]
param(
    [ValidatePattern('^[A-Za-z0-9_-]+$')][string]$Label='Photos',
    [string]$Python='C:\Anaconda\python.exe',
    [switch]$KeepCaptures
)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$root=(Get-Item -LiteralPath (Join-Path $PSScriptRoot '..')).FullName
$checks=@('LastWake','LastStrip','RadarWake','RadarStrip','StudioPartsWake','StudioPartsStrip','StreetWake','StreetStrip','GardenWake','GardenStrip','LaneNorth','LaneGarden','LaneWakeA','LaneStripA','StudioWake','StudioStrip','WindWake','WindStrip','LaneWake','LaneStrip','PoolWake','PoolStrip','ReportsWake','ReportsStrip','WingWake','WingStrip','ContactWake','ContactStrip','LockWake','LockStrip','GroundWake','GroundStrip','DriveWake','DriveStrip','GlassWake','GlassStrip','ToolsWake','ToolsStrip','SeatsWake','SeatsStrip','Menu','MenuStrip','WreckBlue','WalkWake','WalkStrip','ScoutWake','ScoutStrip','CablesStrip','CoverWake','CoverStrip','DrainStrip','MotorWake','MotorStrip','ArenaWake','ArenaStrip','LayoutWake','LayoutStrip','LayoutBreakWake','LayoutBreakStrip','HangarWake','HangarStrip','Channel','TourWake','TourStrip')
foreach($case in $checks){
    $file=Join-Path $root "Logs\$Label-$case.log"
    if(!(Test-Path -LiteralPath $file) -or !(Select-String -Quiet -LiteralPath $file -Pattern 'S67_DONE checks=\d+ failures=0\b')){throw "请先运行 .\Production\Test67.ps1 -Suite Media -Label $Label"}
}
$target=Join-Path $root '实机预览'
$null=New-Item -ItemType Directory -Force -Path $target
if((Get-Item -LiteralPath $target).Attributes.HasFlag([IO.FileAttributes]::ReparsePoint)){throw '实机预览路径不能是重定向目录'}
$pageFile=Join-Path $PSScriptRoot '现场对照.html'
$page=Get-Content -Raw -LiteralPath $pageFile
$body=[regex]::Match($page,'(?s)<script id="frames" type="application/json">(.*?)</script>')
if(!$body.Success){throw '缺少实机图集清单'}
$catalog=$body.Groups[1].Value|ConvertFrom-Json -AsHashtable
if($catalog.Count -lt 1){throw '空清单'}
$items=@(
    foreach($entry in $catalog){
        if($entry['region'] -notin @('Wake','Strip') -or !$entry['group'] -or !$entry['frame']){throw '无法识别的图集条目'}
        foreach($key in 'frame','after','fix'){
            if(!$entry.Contains($key)){continue}
            $stem=$entry[$key]
            if($stem -cnotmatch '^[A-Za-z0-9_-]+$'){throw "无效的图片名称 $stem"}
            $stem+'.png'
        }
    }
) | Sort-Object -Unique
# Keep a complete, decoded export before changing any published photo.
$raw=Get-Item -LiteralPath (Join-Path $root 'Captures')
$logs=Get-Item -LiteralPath (Join-Path $root 'Logs')
$encoder=Join-Path $root 'Art\Preview67.py'
$folder=Join-Path $logs.FullName 'PhotoExport67'
foreach($obj in @($raw,$logs)){
    if($obj.Attributes.HasFlag([IO.FileAttributes]::ReparsePoint)){throw $obj.FullName}
}
$index=Join-Path $target 'index.html'
foreach($path in @($folder,$index)){
    if((Test-Path -LiteralPath $path) -and (Get-Item -LiteralPath $path -Force).Attributes.HasFlag([IO.FileAttributes]::ReparsePoint)){throw $path}
}
$written=[System.Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
foreach($case in $checks+@('Reel-Verification')){
    $fn=if($case -eq 'Reel-Verification'){'Reel-Verification.log'}else{"$Label-$case.log"}
    $file=Join-Path $logs.FullName $fn
    if(!(Test-Path -LiteralPath $file)){continue}
    foreach($entry in (Select-String -LiteralPath $file -Pattern '^S67_PHOTO ([a-zA-Z0-9_-]+)$')){
        $null=$written.Add($entry.Matches[0].Groups[1].Value+'.png')
    }
}
$inputs=@(foreach($name in $items){
    $src=Get-Item -LiteralPath (Join-Path $raw.FullName $name) -Force
    if($src.PSIsContainer -or $src.DirectoryName -ne $raw.FullName -or $src.Attributes.HasFlag([IO.FileAttributes]::ReparsePoint)){throw $name}
    if(!$KeepCaptures -and !$written.Contains($name)){throw "没有找到本轮采集记录，先运行 Media 和 Film67 -Stage Verify 或指定 -KeepCaptures，缺少 $name"}
    $src
})
& $Python -X utf8 $encoder
if($LASTEXITCODE -ne 0){throw '图集编码或画面核对失败，保留原图'}
$export=Get-Item -LiteralPath $folder -Force
if($export.FullName -ne $folder -or $export.Attributes.HasFlag([IO.FileAttributes]::ReparsePoint)){throw $folder}
$ready=@(foreach($png in $inputs){
    $name=$png.BaseName+'.webp'
    $photo=Get-Item -LiteralPath (Join-Path $folder $name) -Force
    if($photo.DirectoryName -ne $folder -or $photo.Length -lt 1024 -or $photo.Attributes.HasFlag([IO.FileAttributes]::ReparsePoint)){throw $photo.FullName}
    $dest=Join-Path $target $name
    if((Test-Path -LiteralPath $dest) -and (Get-Item -LiteralPath $dest -Force).Attributes.HasFlag([IO.FileAttributes]::ReparsePoint)){throw $dest}
    $photo
})
foreach($photo in $ready){
    $dest=Join-Path $target $photo.Name
    Copy-Item -LiteralPath $photo.FullName -Destination $dest -Force
    if((Get-FileHash -LiteralPath $dest).Hash -ne (Get-FileHash -LiteralPath $photo.FullName).Hash){throw $photo.Name}
}
Copy-Item -LiteralPath $pageFile -Destination $index -Force
if((Get-FileHash -LiteralPath $index).Hash -ne (Get-FileHash -LiteralPath $pageFile).Hash){throw '预览页校验失败'}
Write-Output "S67_PHOTOS cards=$($catalog.Count) files=$($items.Count) width=1920 height=1080 target=$target"
foreach($photo in $ready){Remove-Item -LiteralPath $photo.FullName -ErrorAction Stop}
if(!$KeepCaptures){
    # Only consume generated photos named by the current manifest AND the run logs.
    foreach($src in $inputs){
        $now=Get-Item -LiteralPath $src.FullName -Force
        if($now.Length -ne $src.Length -or $now.LastWriteTimeUtc -ne $src.LastWriteTimeUtc -or $now.Attributes.HasFlag([IO.FileAttributes]::ReparsePoint)){throw $now.FullName}
    }
    foreach($src in $inputs){Remove-Item -LiteralPath $src.FullName -ErrorAction Stop}
    Write-Output "S67_PHOTO_CLEAN files=$($inputs.Count) bytes=$(($inputs|Measure-Object Length -Sum).Sum)"
}
