#Requires -Version 7.2
[CmdletBinding()]
param([string]$Destination=$PSScriptRoot,[switch]$UiTest)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if(!(Test-Path -LiteralPath $compiler)){$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'}
[void][IO.Directory]::CreateDirectory($Destination)
$exe=Join-Path $Destination '67风云一键构建.exe'
$icon=Join-Path $Destination 'Cube.ico'
$images=foreach($n in 16,24,32,48,64,128,256){
    $image=[Drawing.Bitmap]::new($n,$n)
    $g=[Drawing.Graphics]::FromImage($image)
    $g.SmoothingMode='AntiAlias'
    $g.ScaleTransform($n/64.0,$n/64.0)
    $b=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(14,24,34))
    $buffer=[IO.MemoryStream]::new()
    try {
        foreach($face in @(
            @{Color='#101B26';Points=@(32,0,61,16,61,48,32,64,3,48,3,16)},
            @{Color='#FFD34A';Points=@(32,5,54,17,32,29,10,17)},
            @{Color='#56E3BF';Points=@(8,21,30,33,30,58,8,46)},
            @{Color='#238F8F';Points=@(34,33,56,21,56,46,34,58)}
        )){
            $b.Color=[Drawing.ColorTranslator]::FromHtml($face.Color)
            $pts=for($i=0;$i -lt $face.Points.Count;$i+=2) {
                [Drawing.Point]::new($face.Points[$i],$face.Points[($i+1)])
            }
            $g.FillPolygon($b,[Drawing.Point[]]$pts)
        }
        $image.Save($buffer,[Drawing.Imaging.ImageFormat]::Png)
        [pscustomobject]@{Size=$n;Bytes=$buffer.ToArray()}
    }finally{$g.Dispose();$image.Dispose();$b.Dispose();$buffer.Dispose()}
}
$writer=[IO.BinaryWriter]::new([IO.File]::Create($icon))
try{
    $writer.Write([uint16]0);$writer.Write([uint16]1);$writer.Write([uint16]$images.Count)
    $offset=6+16*$images.Count
    foreach($image in $images) {
        $writer.Write([byte]($image.Size%256));$writer.Write([byte]($image.Size%256))
        $writer.Write([uint16]0);$writer.Write([uint16]1);$writer.Write([uint16]32)
        $writer.Write([int]$image.Bytes.Length);$writer.Write([int]$offset)
        $offset+=$image.Bytes.Length
    }
    foreach($image in $images){$writer.Write([byte[]]$image.Bytes)}
}finally{$writer.Dispose()}
$flags=@('/nologo','/target:winexe','/codepage:65001','/optimize+','/platform:anycpu',
    '/r:System.Drawing.dll','/r:System.Windows.Forms.dll','/r:System.IO.Compression.dll',
    '/r:System.IO.Compression.FileSystem.dll',"/win32icon:$icon","/out:$exe")
if($UiTest){$flags+='/define:BUILD_UI_TEST'}
& $compiler @flags "$PSScriptRoot\Builder.cs" "$PSScriptRoot\Metadata.cs" "$PSScriptRoot\Window.cs"
if($LASTEXITCODE){throw '构建器编译失败'}
Get-Item -LiteralPath $exe|Select-Object FullName,Length
