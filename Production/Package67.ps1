#Requires -Version 7.2
# UTF-8 filenames in all packages. Use PowerShell from any working directory.
[CmdletBinding()]
param(
    [Parameter(ParameterSetName='PCVR')][switch]$PCVROnly,
    [Parameter(ParameterSetName='Player')][switch]$PlayerOnly,
    [Parameter(ParameterSetName='Source')][switch]$SourceOnly
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = (Get-Item -LiteralPath (Join-Path $PSScriptRoot '..')).FullName
$win = Join-Path $root 'Windows'
$manual = Join-Path $root 'Production\游玩说明.txt'
$exe = Join-Path $win '67风云.exe'
& (Join-Path $PSScriptRoot 'Map67.ps1') -Stage Check
if (!$SourceOnly -and !$PCVROnly) {
if (!(Test-Path -LiteralPath $exe -PathType Leaf)) { throw "请先在 Unity 中构建 $exe" }
if ((Get-Item -LiteralPath $win).Attributes.HasFlag([IO.FileAttributes]::ReparsePoint)) { throw 'Windows 是重定向目录' }
$builtMaps = Join-Path $win '67风云_Data\StreamingAssets'
$sectorNames = @('Wake.v67','Strip.v67')
if (@(Get-ChildItem -LiteralPath $builtMaps -Filter '*.v67' -File).Count -ne 2) { throw '玩家版应只包含两张地图' }
foreach ($name in $sectorNames) {
    $sourceHash = (Get-FileHash -LiteralPath (Join-Path $root 'Assets\StreamingAssets' $name)).Hash
    $playerHash = (Get-FileHash -LiteralPath (Join-Path $builtMaps $name)).Hash
    if ($sourceHash -cne $playerHash) { throw "Windows 版地图与工程不符 $name" }
}
$guide = (Get-Content -LiteralPath $manual -Raw) -replace '\r?\n', "`r`n"
Set-Content -NoNewline -Encoding utf8BOM -LiteralPath (Join-Path $win '游玩说明.txt') -Value $guide
}

function Get-Storm67Files([string]$Base, [string[]]$Items) {
    $out = foreach ($part in $Items) {
        $entry = Get-Item -LiteralPath (Join-Path $Base $part) -Force
        if ($entry.Attributes.HasFlag([IO.FileAttributes]::ReparsePoint)) { throw "跳过重定向目录 $part" }
        if ($entry.PSIsContainer) {
            Get-ChildItem -LiteralPath $entry.FullName -Recurse -File -Force | Where-Object {
                $_.Name -notin @('Thumbs.db','desktop.ini','.DS_Store') -and $_.Extension -notin @('.log','.tmp','.user','.bak')
            }
        } else { $entry }
    }
    $out | Sort-Object -Property FullName -Unique
}

function New-Storm67Package([string]$Base, [string]$Title, [string]$Name, [string[]]$Items) {
    $dest = Join-Path $root $Name
    $pending = Join-Path $root ($Name + '.' + [Guid]::NewGuid().ToString('N') + '.partial')
    $files = @(Get-Storm67Files $Base $Items)
    if ($files.Count -eq 0) { throw '文件列表为空' }
    $expected = @{}
    $size = [long]0
    $zip = [IO.Compression.ZipFile]::Open($pending,[IO.Compression.ZipArchiveMode]::Create,[Text.Encoding]::UTF8)
    try {
        foreach ($file in $files) {
            $rel = [IO.Path]::GetRelativePath($Base, $file.FullName).Replace('\','/')
            if ($rel.StartsWith('../') -or [IO.Path]::IsPathRooted($rel) -or $file.Attributes.HasFlag([IO.FileAttributes]::ReparsePoint)) { throw "无效路径 $rel" }
            $key = "$Title/$rel"
            $expected.Add($key,(Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash)
            $null = [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$file.FullName,$key,[IO.Compression.CompressionLevel]::Optimal)
            $size += $file.Length
        }
    } finally { $zip.Dispose() }
    $zip = [IO.Compression.ZipFile]::Open($pending,[IO.Compression.ZipArchiveMode]::Read,[Text.Encoding]::UTF8)
    try {
        if ($zip.Entries.Count -ne $files.Count) { throw '压缩条目数不匹配' }
        foreach ($item in $zip.Entries) {
            if (!$expected.ContainsKey($item.FullName)) { throw "额外条目 $($item.FullName)" }
            $stream = $item.Open()
            try { $hash = (Get-FileHash -InputStream $stream -Algorithm SHA256).Hash }
            finally { $stream.Dispose() }
            if ($hash -cne $expected[$item.FullName]) { throw "内容校验失败 $($item.FullName)" }
            $expected.Remove($item.FullName)
        }
        if ($expected.Count -ne 0) { throw '缺少条目' }
    } finally { $zip.Dispose() }
    [IO.File]::Move($pending,$dest,$true)
    $packed = (Get-Item -LiteralPath $dest).Length
    $sha = (Get-FileHash -LiteralPath $dest -Algorithm SHA256).Hash
    Write-Output "S67_ZIP_OK $Name checked=$($files.Count) raw=$size bytes=$packed SHA256=$sha"
}

if (!$SourceOnly -and !$PlayerOnly) {
    & (Join-Path $PSScriptRoot 'PCVR67.ps1') -Stage Verify
    $pc = Join-Path $root 'PCVR'
    if ((Get-Item -LiteralPath $pc).Attributes.HasFlag([IO.FileAttributes]::ReparsePoint)) { throw 'PCVR 是重定向目录' }
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'PCVR\串流说明.txt') -Destination (Join-Path $pc '串流说明.txt') -Force
    $items = @('67风云-PCVR.exe','UnityCrashHandler64.exe','UnityPlayer.dll','67风云-PCVR_Data','MonoBleedingEdge','串流说明.txt')
    if (Test-Path -LiteralPath "$pc\模拟预览.html") {
        $id = (Get-FileHash -LiteralPath "$pc\67风云-PCVR_Data\Managed\Assembly-CSharp.dll").Hash
        if (!(Get-Content -LiteralPath "$pc\模拟预览.html" -Raw).Contains($id)) { throw '请先重新生成与本次构建一致的预览' }
        $items += @('模拟预览.html','画面')
    }
    New-Storm67Package $pc '67风云-PCVR' '67风云-PCVR.zip' $items
}
if ($PCVROnly) { return }
if (!$SourceOnly) {
New-Storm67Package $win '67风云' '67风云-Windows-x64.zip' @(
    '67风云.exe','UnityCrashHandler64.exe','UnityPlayer.dll','67风云_Data','MonoBleedingEdge','游玩说明.txt'
)
}
if ($PlayerOnly) { return }
New-Storm67Package $root '67风云-工程' '67风云-工程源码.zip' @(
    'Assets','Packages','ProjectSettings','README.md','工作日志.md','CONTRIBUTING.md','.gitignore','.gitattributes','.github',
    'Art\67风云.blend','Art\Check67.py','Art\Forge67.py','Art\Outfit67.py','Art\Transport67.py','Art\Cut67.py','Art\Preview67.py',
    'Art\ReadCarriers67.py','Art\BakeCarriers67.py','Art\Arsenal67.py','Art\ImportScore67.py','Production\Carriers',
    'Art\Atlas67.py','Art\ReadKits67.py','Art\KitBlocks67.py','Art\Fit67.json','Art\FieldKit67.py','Art\Tune67.py',
    'Art\Setbacks67.py','Art\PicoType67.py','Art\WebAssets','Production\Pico67.ps1','Production\Pico',
    'PICO\游玩说明.txt','Production\PCVR67.ps1','Production\PCVRTest67.ps1','Production\PCVR',
    'Production\Kits67.ps1','Production\BuildFoley67.py','Production\声音素材.md','Art\ReadScenery.py','Art\Fields67.py','Art\Stamp67.py','Art\Cook67.py','Art\Contours67.py',
    'Art\Mesh67.py','Art\Plan67.py','Art\Support67.py','Art\Pack67.py','Art\Surface67.py','Production\Map67.ps1','Production\Film67.ps1','Production\Preview67.ps1','Production\现场对照.html',
    'Production\游玩说明.txt','Production\Layout.md','Production\测试记录.md','Production\Test67.ps1','Production\Package67.ps1'
)
