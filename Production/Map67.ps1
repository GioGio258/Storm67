#Requires -Version 7.2
# Rebuild only the two V677 sectors. Neither Blender source is saved by this script.
[CmdletBinding()]
param(
    [ValidateSet('Check','All','Pack')][string]$Stage='Check',
    [string]$Scenes='C:\ACG Blender\战地风云6 地图',
    [string]$Blender='C:\Program Files\Blender Foundation\Blender 5.2\blender.exe',
    [string]$Python='C:\Anaconda\python.exe'
)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$root=(Get-Item -LiteralPath (Join-Path $PSScriptRoot '..')).FullName
$art=Join-Path $root 'Art'
$logs=Join-Path $root 'Logs'
$names=@('17 威克岛.blend','19 拉斯维加斯大道.blend')
$sectors=@('Wake.v67','Strip.v67')
function Invoke-Storm67Stage([string]$Program,[string[]]$Arguments) {
    & $Program @Arguments
    if ($LASTEXITCODE -ne 0) {throw "转换失败 $Program $Arguments"}
}
function Test-Storm67Sectors {
    $atlas = Get-Content -Raw -Encoding utf8 -LiteralPath (Join-Path $root 'Assets\Resources\Tide\Routes.json') | ConvertFrom-Json
    if ($atlas.regions.Count -ne 2) {throw '区域数量异常'}
    for ($i=0; $i -lt 2; $i++){
        $region=$atlas.regions[$i]
        $key=[IO.Path]::GetFileNameWithoutExtension($sectors[$i])
        $plan=Get-Content -Raw -Encoding utf8 -LiteralPath (Join-Path $root "Assets/Resources/Tide/${key}Passages.json") | ConvertFrom-Json
        if($plan.bays.Count -ne @(30,47)[$i] -or ($plan.bays.title | Sort-Object -Unique).Count -ne $plan.bays.Count){
            throw "室内通道表不完整 $key"
        }
        foreach($bay in $plan.bays){
            if($bay.run -le 1 -or $bay.width -lt 2 -or [Math]::Abs($bay.x) -ge 320 -or [Math]::Abs($bay.z) -ge 256) {
                throw "通道坐标异常 $($bay.title)"
            }
        }
        Write-Output "S67_INTERIORS_OK $key corridors=$($plan.bays.Count)"
        $flags=@($region.conquest.points.id) -join ''
        if ($flags -cne @('ABCDEFG','ABCDE')[$i] -or $region.breakthrough.points.Count -ne @(10,6)[$i]) { throw "据点分组错误 $i" }
        if ($i -eq 0) {
            $wreck=$region.conquest.points[6]
            if ($wreck.source -ne 7 -or $wreck.outline.Count -ne 8 -or $wreck.spawns.Count -ne 10 -or
                [Math]::Abs($wreck.x-24.6839) -gt .005 -or [Math]::Abs($wreck.z-5.9625) -gt .005) {throw '威克岛 G 点与原 G 输入记录不一致'}
        }
        foreach ($mode in @($region.conquest,$region.breakthrough)) {
            if ($mode.headquarters.Count -ne 2) {throw "总部数量不符 $i"}
            foreach ($flag in $mode.points) {
                if ($flag.outline.Count -lt 6 -or $flag.outline.Count % 2 -ne 0 -or $flag.entries.Count -ne 4 -or $flag.spawns.Count % 2 -ne 0) {throw "据点边界或出生位置数据异常 $i $($flag.id)"}
            }
        }
        Write-Output "S67_LAYOUT_OK $i flags=$flags sectors=$($region.breakthrough.points.Count/2)"
        $file = Get-Item -LiteralPath (Join-Path $root 'Assets\StreamingAssets' $sectors[$i]) -ErrorAction Stop
        $reader=[IO.BinaryReader]::new($file.OpenRead())
        try {
            if([Text.Encoding]::ASCII.GetString($reader.ReadBytes(4)) -cne 'V677' -or
                $reader.ReadInt32() -ne $i -or $reader.ReadInt32() -ne 1089 -or $file.Length -lt 10000000) {
                throw "文件头或长度异常 $file"
            }
            $null=$reader.BaseStream.Seek(-655368,[IO.SeekOrigin]::End)
            if($reader.ReadInt32() -ne -1 -or $reader.ReadInt32() -ne 655360) {throw "地图缺少路肩数据 $file"}
        } finally { $reader.Dispose() }
        Write-Output "S67_SECTOR_OK $($file.Name) bytes=$($file.Length) SHA256=$((Get-FileHash -LiteralPath $file.FullName).Hash)"
    }
}
if($Stage -eq 'Check') {
    $layers=Get-Item -LiteralPath (Join-Path $root 'Assets\Resources\Tide\Ground67.bytes')
    if($layers.Length -ne 17825792){throw '地表材质数据不完整'}
    Test-Storm67Sectors; return }
if(!(Test-Path -LiteralPath $Python -PathType Leaf)){throw "请指定 Python 路径 $Python"}
Invoke-Storm67Stage $Python @('-c','import numpy, scipy, numba, PIL')
if($Stage -eq 'All'){
    if(!(Test-Path -LiteralPath $Blender -PathType Leaf)){throw "请指定 Blender 路径 $Blender"}
    $files=@($names | ForEach-Object { Get-Item -LiteralPath (Join-Path $Scenes $_) })
    $null=New-Item -ItemType Directory -Force -Path $logs
    for ($i=0; $i -lt 2; $i++) {
        $path=$files[$i].FullName
        $before=(Get-FileHash -LiteralPath $path).Hash
        Invoke-Storm67Stage $Blender @('--background','--factory-startup','--disable-autoexec',$path,'--python-exit-code','1','--python',(Join-Path $art 'ReadScenery.py'),'--',"$i")
        if((Get-FileHash -LiteralPath $path).Hash -cne $before) {throw "读取前后文件哈希不同 $path"}
        Write-Output "S67_SOURCE_OK $($files[$i].Name) SHA256=$before"
    }
    Invoke-Storm67Stage $Python @((Join-Path $art 'Atlas67.py'),(Join-Path $Scenes '据点与复活点.html'))
    Invoke-Storm67Stage $Python @((Join-Path $art 'Cook67.py'),'both')
    Invoke-Storm67Stage $Python @((Join-Path $art 'Contours67.py'))
}
foreach ($i in 0,1) {
    foreach ($entry in "input$i\survey.bin","input$i\survey.json","field$i.npy","roof$i.npy","far$i.npy","land$i.npz") {
        if(!(Test-Path -LiteralPath (Join-Path $logs $entry) -PathType Leaf)) { throw "缺少缓存 $entry。请运行 -Stage All。" }
    }
}
Invoke-Storm67Stage $Python @((Join-Path $art 'Surface67.py'))
Invoke-Storm67Stage $Python @((Join-Path $art 'Pack67.py'),'both')
# Pack67 emits the initial terrain, bridges and skyline. Reapply the measured
# architecture before building the per-mode door overlays for this edition.
$streaming=Join-Path $root 'Assets/StreamingAssets'
$survey=Join-Path $logs 'MapSurvey67'
$cooked=Join-Path $survey 'cooked'
Invoke-Storm67Stage $Python @((Join-Path $art 'Restore67.py'),'--base',$streaming,'--out',$cooked)
foreach($key in 'Wake','Strip'){
    Copy-Item -LiteralPath (Join-Path $cooked "$key.v67") -Destination $streaming -Force
    Copy-Item -LiteralPath (Join-Path $cooked "${key}Passages.json") -Destination (Join-Path $root 'Assets/Resources/Tide') -Force
    Copy-Item -LiteralPath (Join-Path $survey "${key}Openings67.bytes") -Destination (Join-Path $root 'Production/PointRepairs/Survey') -Force
}
Invoke-Storm67Stage $Python @((Join-Path $PSScriptRoot 'PointRepairs/PackTiles.py'),$streaming)
Test-Storm67Sectors
