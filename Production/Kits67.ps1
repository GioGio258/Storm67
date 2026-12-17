#Requires -Version 7.2
# Blender imports are read-only. Rebuild uses Fit67.json without the external source art.
[CmdletBinding()]
param(
    [ValidateSet('Verify','Rebuild','Import','Audio')][string]$Stage='Verify',
    [string]$Source='C:\ACG Blender',
    [string]$Blender='C:\Program Files\Blender Foundation\Blender 5.2\blender.exe',
    [string]$Python='C:\Anaconda\python.exe',
    [string]$FoleySource=''
)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$root=(Get-Item -LiteralPath (Join-Path $PSScriptRoot '..')).FullName
$art=Join-Path $root Art
$game=Join-Path $root 'Assets\Resources\Tide'
$blend=Join-Path $art '67风云.blend'
$baseArgs=@('--background','--factory-startup','--disable-autoexec','--python-exit-code','1')
function Invoke-Storm67KitStage([string]$Program,[string[]]$Arguments){
    & $Program @Arguments
    if($LASTEXITCODE -ne 0){throw "处理失败 $Program $Arguments"}
}
if($Stage -eq 'Import'){
    if(!(Test-Path -LiteralPath $Python -PathType Leaf)){throw "请指定 Python 路径 $Python"}
    $parameters=Join-Path $Source 'Blender预览\茜特拉莉-夏日 枪械适配\音效与参数'
    Invoke-Storm67KitStage $Python @('-X','utf8',(Join-Path $art 'Tune67.py'),$parameters)
}
if($FoleySource){
    if($Stage -ne 'Audio'){throw '仅音效阶段可使用 FoleySource'}
    if(!(Test-Path -LiteralPath $Python -PathType Leaf)){throw "请指定 Python 路径 $Python"}
    Invoke-Storm67KitStage $Python @('-X','utf8',(Join-Path $PSScriptRoot 'BuildFoley67.py'),$FoleySource,(Join-Path $game 'Foley67.bytes'))
}
if($Stage -ne 'Audio'){
    if(!(Test-Path -LiteralPath $Blender -PathType Leaf)){throw "请指定 Blender 路径 $Blender"}
    if($Stage -eq 'Import'){
        Invoke-Storm67KitStage $Blender ($baseArgs+@('--python',(Join-Path $art 'ReadKits67.py'),'--',$Source))
        Invoke-Storm67KitStage $Python @('-X','utf8',(Join-Path $art 'KitBlocks67.py'))
    }
    if($Stage -ne 'Verify'){
        Invoke-Storm67KitStage $Blender ($baseArgs+@('--python',(Join-Path $art 'Forge67.py')))
    }
    $hash=(Get-FileHash -LiteralPath $blend).Hash
    Invoke-Storm67KitStage $Blender ($baseArgs+@($blend,'--python',(Join-Path $art 'Check67.py')))
    if ((Get-FileHash -LiteralPath $blend).Hash -cne $hash){throw '回读时模型库内容改变'}
}
$stock=(Get-Content -Raw -LiteralPath (Join-Path $game 'Speeds.json') -Encoding utf8 | ConvertFrom-Json).slots
if($stock.Count -ne 12){throw '主副武器清单缺少条目'}
$foley=Get-Item -LiteralPath (Join-Path $game 'Foley67.bytes')
$stream=[IO.BinaryReader]::new($foley.OpenRead())
try{
    if($stream.ReadUInt32() -ne 0x31584653 -or $stream.ReadInt32() -ne 12000 -or $stream.ReadInt32() -ne 5){throw '拟音格式错误'}
    for($i=0;$i -lt 5;$i++){
        $samples=$stream.ReadInt32()
        if($samples -lt 16 -or $samples -gt 24000 -or $stream.ReadBytes(2*$samples).Length -ne $samples*2){throw "拟音数据错误 $i"}
    }
    if($stream.BaseStream.Position -ne $stream.BaseStream.Length){throw '拟音数据尾部不完整'}
}finally{$stream.Dispose()}
Write-Output "S67_ITEMS_OK slots=$($stock.Count) foley=5"
