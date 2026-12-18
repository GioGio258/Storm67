# Native WinForms utility. No NuGet restore, installation or administrator privileges.
[CmdletBinding()]
param([string]$Destination=$PSScriptRoot,[switch]$UiTest)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if(!(Test-Path -LiteralPath $csc)){$csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'}
[void][IO.Directory]::CreateDirectory($Destination)
$target=Join-Path $Destination 'GitHub一键更新.exe'
$icon=Join-Path $Destination 'Update.ico'
$frames=foreach($sz in 16,24,32,48,64,128,256){
    $img=[Drawing.Bitmap]::new($sz,$sz)
    $g=[Drawing.Graphics]::FromImage($img)
    $g.SmoothingMode=[Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.ScaleTransform(($sz/64.0),($sz/64.0))
    $ink=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(17,32,47))
    $mint=[Drawing.Pen]::new([Drawing.Color]::FromArgb(91,232,198),5.4)
    $white=[Drawing.Pen]::new([Drawing.Color]::FromArgb(242,248,255),5.4)
    $mint.StartCap=$mint.EndCap=$white.StartCap=$white.EndCap=[Drawing.Drawing2D.LineCap]::Round
    $buf=[IO.MemoryStream]::new()
    try{
        $g.FillRectangle($ink,2,14,60,36)
        $g.FillRectangle($ink,14,2,36,60)
        foreach($a in 2,38){foreach($b in 2,38){$g.FillEllipse($ink,$a,$b,24,24)}}
        $g.DrawLine($mint,32,14,32,37)
        $g.DrawLine($mint,21,28,32,39)
        $g.DrawLine($mint,43,28,32,39)
        $g.DrawLine($white,16,42,16,49)
        $g.DrawLine($white,16,49,48,49)
        $g.DrawLine($white,48,42,48,49)
        $img.Save($buf,[Drawing.Imaging.ImageFormat]::Png)
        [pscustomobject]@{Size=$sz;Data=$buf.ToArray()}
    }finally{$g.Dispose();$ink.Dispose();$mint.Dispose();$white.Dispose();$img.Dispose();$buf.Dispose()}
}
$writer=[IO.BinaryWriter]::new([IO.File]::Create($icon))
try{
    $writer.Write([uint16]0);$writer.Write([uint16]1);$writer.Write([uint16]$frames.Count)
    $offset=6+16*$frames.Count
    foreach($f in $frames){
        $writer.Write([byte]($f.Size%256));$writer.Write([byte]($f.Size%256));$writer.Write([uint16]0)
        $writer.Write([uint16]1);$writer.Write([uint16]32)
        $writer.Write([int]$f.Data.Length);$writer.Write([int]$offset)
        $offset+=$f.Data.Length
    }
    foreach($f in $frames){$writer.Write([byte[]]$f.Data)}
}finally{$writer.Dispose()}
$flags=@('/nologo','/target:winexe','/codepage:65001','/optimize+','/platform:anycpu',
    '/r:System.dll','/r:System.Core.dll','/r:System.Drawing.dll','/r:System.Windows.Forms.dll','/r:System.Web.Extensions.dll',
    "/win32icon:$icon","/out:$target")
if($UiTest){$flags+='/define:UPDATER_UI_TEST'}
& $csc @flags "$PSScriptRoot\Window.cs" "$PSScriptRoot\UpdateEngine.cs" "$PSScriptRoot\StormSync.cs" "$PSScriptRoot\SaveBackup.cs"
if($LASTEXITCODE){throw 'Compilation failed'}
Get-Item -LiteralPath $target | Select-Object FullName,Length
