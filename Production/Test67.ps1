#Requires -Version 7.2
# Run the shipping executable and keep per-case reports in Logs.
[CmdletBinding()]
param(
    [ValidateSet('Smoke','Release','Sectors','Physics','Matches','Media','Sides','Loadouts','Spawns','Vehicles','FieldKits','Studio','Lanes','Upgrade','Pico')][string]$Suite='Smoke',
    [ValidatePattern('^[A-Za-z0-9_-]+$')][string]$Label='QA',
    [switch]$Candidate,
    [switch]$PicoShots
)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$root = (Get-Item -LiteralPath (Join-Path $PSScriptRoot '..')).FullName
$buildRoot=if($Candidate){Join-Path $root 'Logs\Candidate67'}else{$root}
$exe=Join-Path $buildRoot 'Windows\67风云.exe'
if (!(Test-Path -LiteralPath $exe -PathType Leaf)) { throw "没有找到 $exe" }
$logs = Join-Path $root 'Logs'
$null = New-Item -ItemType Directory -Force -Path $logs
$cases = [ordered]@{
    LastWake='-s67-last -fine'
    LastStrip='-s67-last -strip -amber -fasttick -fine'
    LastFast='-s67-last -ultratick -amber -low'
    LastSlow='-s67-last -strip -slowtick -breach'
    RadarWake='-s67-radar -breach -fine'
    RadarStrip='-s67-radar -breach -strip -fine'
    StudioPartsWake='-s67-studio -parts -fine'
    StudioPartsStrip='-s67-studio -strip -parts -fine'
    StudioCityWake='-s67-studio -cityparts'
    StudioCityStrip='-s67-studio -cityparts -strip'
    StreetWake='-s67-street -fine'
    StreetStrip='-s67-street -strip -fine'
    StreetWakeB='-s67-street -breach -amber -low'
    StreetStripB='-s67-street -breach -strip'
    GardenWake='-s67-garden -fine'
    GardenStrip='-s67-garden -strip -fine'
    GardenWakeB='-s67-garden -breach -low'
    GardenStripB='-s67-garden -strip -breach -low'
    StudioWake='-s67-studio -fine'
    StudioStrip='-s67-studio -strip -fine'
    StudioWakeB='-s67-studio -breach -amber -low'
    StudioStripB='-s67-studio -strip -breach -amber'
    StudioCross='-s67-studio -switchlab'
    WindWake='-s67-haze -fine'
    WindStrip='-s67-haze -strip -fine'
    WindLite='-s67-haze -low'
    LaneWake='-s67-lanes'
    LaneStrip='-s67-lanes -strip'
    LaneNorth='-s67-lanes -alternate -amber'
    LaneGarden='-s67-lanes -strip -alternate -amber'
    LaneWakeA='-s67-lanes -breach'
    LaneStripA='-s67-lanes -breach -strip'
    LaneWakeAR='-s67-lanes -breach -amber'
    LaneStripAR='-s67-lanes -breach -strip -amber'
    LaneWakeB='-s67-lanes -breach -alternate'
    LaneStripB='-s67-lanes -breach -strip -alternate'
    LaneWakeBR='-s67-lanes -breach -alternate -amber'
    LaneStripBR='-s67-lanes -breach -strip -alternate -amber'
    Menu='-s67-menu'
    MenuStrip='-s67-menu -strip'
    GroundWake='-s67-ground -fine'
    GroundStrip='-s67-ground -strip -fine'
    GlassWake='-s67-glass -fine'
    GlassStrip='-s67-glass -strip -fine'
    Glass55='-s67-glass -coarsetick'
    Glass94='-s67-glass -strip -fasttick'
    ToolsWake='-s67-tools -fine'
    FieldKitsWake='-s67-kits'
    FieldKitsStrip='-s67-kits -strip'
    FieldWeatherStrip='-s67-weather-editor -strip'
    ToolsStrip='-s67-tools -strip -fine'
    ToolsWake21='-s67-tools -coarsetick'
    ToolsStrip60='-s67-tools -fasttick -strip'
    DriveWake='-s67-drive -fine'
    DriveStrip='-s67-drive -strip -fine'
    DriveWake21='-s67-drive -coarsetick'
    DriveStrip60='-s67-drive -strip -fasttick'
    SeatsWake='-s67-seats -fine'
    SeatsStrip='-s67-seats -strip -fine'
    SeatsWake21='-s67-seats -coarsetick'
    SeatsStrip60='-s67-seats -fasttick -strip'
    PoolWake='-s67-pool -breach -fine'
    PoolStrip='-s67-pool -breach -strip -amber -fine'
    PoolBlue='-s67-pool -small'
    PoolRed='-s67-pool -strip -amber -full'
    PoolIslandRear='-s67-pool -breach -amber'
    PoolCityAdvance='-s67-pool -breach -strip'
    PoolClaimBoat='-s67-pool -small -claim'
    PoolClaimCar='-s67-pool -strip -amber -claim'
    ReportsIslandOther='-s67-report -amber'
    ReportsCityOther='-s67-report -strip'
    ReportsWake='-s67-report -fine'
    ReportsStrip='-s67-report -strip -amber -fine'
    WingWake='-s67-wing -fine'
    WingStrip='-s67-wing -strip -fine'
    WingStrip15='-s67-wing -strip -slowtick'
    WingWake21='-s67-wing -coarsetick -amber'
    WingStrip60='-s67-wing -strip -fasttick -amber'
    WingWake120='-s67-wing -ultratick'
    LockWake='-s67-lock -fine'
    LockStrip='-s67-lock -fine -strip -amber'
    ContactWake='-s67-contact -fine'
    ContactStrip='-s67-contact -strip -fine'
    ContactWake15='-s67-contact -slowtick'
    ContactStrip21='-s67-contact -strip -coarsetick -amber'
    ContactWake60='-s67-contact -fasttick -amber'
    ContactStrip120='-s67-contact -strip -ultratick'
    LayoutWake='-s67-routes'
    LayoutStrip='-s67-routes -strip'
    LayoutBreakWake='-s67-routes -breach'
    LayoutBreakStrip='-s67-routes -breach -strip'
    WalkWake='-s67-walk'
    WalkStrip='-s67-walk -strip'
    WalkWakeBreach='-s67-walk -breach -amber'
    WalkStripBreach='-s67-walk -strip -breach -amber'
    WreckBlue='-s67-wreck -fine'
    WreckOrange='-s67-wreck -amber'
    NoCablesWake='-s67-cables'
    CablesWake='-s67-cables -customroutes -quick'
    SquadWake='-s67-squad -full'
    SquadStrip='-s67-squad -strip -breach -amber'
    Reloads='-s67-reloads -fine'
    CablesStrip21='-s67-cables -strip -coarsetick -quick'
    CablesStrip60='-s67-cables -strip -fasttick -quick'
    CablesBreakStrip='-s67-cables -strip -breach -quick'
    CablesStrip='-s67-cables -strip -fine'
    DrainStrip='-s67-drain -strip'
    DrainStrip21='-s67-drain -strip -coarsetick'
    DrainStrip60='-s67-drain -strip -fasttick'
    DrainBreakStrip='-s67-drain -strip -breach'
    MotorWake21='-s67-motor -coarsetick'
    MotorWake='-s67-motor'
    MotorWake60='-s67-motor -fasttick'
    MotorStrip='-s67-motor -strip'
    MotorStripAmber='-s67-motor -strip -amber'
    TourWake='-s67-tour -fine'
    TourStrip='-s67-tour -fine -strip'
    RallyWake='-s67-rally'
    RallyStrip='-s67-rally -strip'
    RallyWakeAmber='-s67-rally -amber'
    RallyStripAmber='-s67-rally -strip -amber'
    RallyIsleAtk='-s67-rally -breach'
    RallyIsleDef='-s67-rally -breach -amber'
    RallyCityAtk='-s67-rally -strip -breach'
    RallyCityDef='-s67-rally -strip -breach -amber'
    FrontWake='-s67-front'
    FrontStrip='-s67-front -strip'
    CoverWake='-s67-cover -fine'
    CoverStrip='-s67-cover -strip -fine'
    SurgeBreakWake='-s67-surge -breach'
    SurgeBreakStrip='-s67-surge -breach -strip'
    SurgeWake='-s67-surge'
    SurgeStrip='-s67-surge -strip'
    DistrictWake='-s67-district'
    DistrictStrip='-s67-district -strip'
    Channel='-s67-sea -fine'
    Damage='-s67-soak'
    Damage21='-s67-soak -coarsetick'
    Damage60='-s67-soak -fasttick'
    LobbyWake='-s67-check'
    LobbyStrip='-s67-check -strip'
    Reset='-s67-reset'
    ScoutWake='-s67-scout -kit -fine'
    ScoutStrip='-s67-scout -kit -fine -strip'
    HangarWake='-s67-yard -fine'
    HangarStrip='-s67-yard -fine -strip'
    CrewWake='-s67-crew'
    CrewStrip='-s67-crew -strip'
    CrewWakeAmber='-s67-crew -amber'
    CrewStripAmber='-s67-crew -strip -amber'
    CrewWakeAttack='-s67-crew -breach'
    CrewStripAttack='-s67-crew -strip -breach'
    CrewWakeDefend='-s67-crew -breach -amber'
    CrewStripDefend='-s67-crew -strip -breach -amber'
    ArenaWake='-s67-arena'
    ArenaStrip='-s67-arena -strip'
    FleetWake='-s67-roster'
    FleetStrip='-s67-roster -strip'
    FleetWakeAmber='-s67-roster -amber'
    FleetStripAmber='-s67-roster -strip -amber'
    FleetBreakWake='-s67-roster -breach'
    FleetBreakStrip='-s67-roster -strip -breach'
    FleetBreakWakeAmber='-s67-roster -breach -amber'
    FleetBreakStripAmber='-s67-roster -strip -breach -amber'
    CoverBreakWake='-s67-cover -breach'
    CoverBreakStrip='-s67-cover -strip -breach'
    FloorsWake='-s67-gallery'
    FloorsStrip='-s67-gallery -strip'
    SkyWake='-s67-sky'
    SkyStrip='-s67-sky -strip'
    BenchWake='-s67-bench -full'
    BenchStrip='-s67-bench -full -strip'
    BenchStormWake='-s67-bench -full -squall'
    BenchStormStrip='-s67-bench -full -strip -squall'
    BenchFineWake='-s67-bench -full -fine'
    BenchFineStrip='-s67-bench -full -fine -strip'
    ConquestWake='-s67-sim'
    ConquestStrip='-s67-sim -short -strip -amber'
    ConquestWake24='-s67-sim -short -small -amber'
    ConquestStrip64='-s67-sim -full -strip'
    BreachWake64='-s67-sim -full -breach -short'
    BreachStrip24='-s67-sim -small -strip -breach -short'
    BreachWake='-s67-sim -breach'
    BreachStrip='-s67-sim -strip -breach -amber'
    BreachStrip64='-s67-sim -full -strip -breach -short'
    BreachWake24='-s67-sim -small -amber -breach'
}
if ($Suite -eq 'Pico') {
    $apk=Join-Path $root 'PICO\67风云-PICO4Ultra.apk'
    if(!(Test-Path -LiteralPath $apk -PathType Leaf)){throw "未生成 PICO 安装包 $apk"}
    $hash=(Get-FileHash -LiteralPath $apk).Hash
    if($hash -ne ((Get-Content -LiteralPath ($apk+'.sha256') -Raw).Trim() -split '\s+')[0]){throw 'PICO 发布包与校验文件不一致'}
    Write-Output "S67_PICO_BUILD APK=$hash DLL=$((Get-FileHash -LiteralPath (Join-Path $buildRoot 'Windows\67风云_Data\Managed\Assembly-CSharp.dll')).Hash)"
    $base='-s67-pico -s67-package "'+$apk+'"'
    $cases=[ordered]@{
        PicoWake=$base+' -low -small'
        PicoStrip=$base+' -strip -breach -small -low'
        PicoWakeBreach=$base+' -amber -breach'
        PicoStripConquest=$base+' -strip -full -fine -amber'
        PicoCycle=$base+' -pico-cycle -low -small'
    }
}
if ($Suite -eq 'Sides') {
    # Swap the local role on both maps for each team size. Keep the same round lengths on either side.
    $cases = [ordered]@{
        Wake40Amber='-s67-sim -amber'
        Strip40Blue='-s67-sim -short -strip'
        Wake24Blue='-s67-sim -short -small'
        Strip64Amber='-s67-sim -full -strip -amber'
        Wake64Blue='-s67-sim -short -full'
        Strip24Amber='-s67-sim -short -strip -small -amber'
        Wake64Amber='-s67-sim -short -full -amber'
        Strip24Blue='-s67-sim -short -strip -small'
        Wake40Blue='-s67-sim'
        Strip40Amber='-s67-sim -short -strip -amber'
        Wake24Amber='-s67-sim -short -small -amber'
        Strip64Blue='-s67-sim -strip -full'
    }
}
if ($Suite -eq 'Media') {
    $manifest=Get-Content -LiteralPath (Join-Path $PSScriptRoot '现场对照.html') -Raw
    $entries=[regex]::Match($manifest,'(?s)<script id="frames" type="application/json">(.*?)</script>').Groups[1].Value|ConvertFrom-Json -AsHashtable
    $photos=@(foreach($entry in $entries){
        foreach($key in 'frame','after','fix'){
            if(!$entry.Contains($key)){continue}
            $stem=$entry[$key]
            if($stem -cnotmatch '^[A-Za-z0-9_-]+$'){throw "无效的图片名称 $stem"}
            if($stem -cnotmatch '^Film[0-9]+$'){$stem}
        }
    }) | Sort-Object -Unique
    if(!$photos){throw '图集缺少采集清单'}
    $argsPhotos=' -photo-set '+($photos -join ',')
}
$checks=0
$passed=0
$failed=@()
foreach ($item in $cases.GetEnumerator()) {
    $id=$item.Key
    if ($Suite -eq 'FieldKits' -and $id -notmatch '^Field(Kits|Weather)') { continue }
    if ($Suite -eq 'Studio' -and $id -notmatch '^Studio') { continue }
    if ($Suite -eq 'Lanes' -and $id -notmatch '^Lane') { continue }
    if ($Suite -eq 'Upgrade' -and $id -notmatch '^(Last|Radar|Studio|Garden|Street|Wind|Lane|Wing)') { continue }
    if ($Suite -eq 'Vehicles' -and $id -notmatch '^(Last|Radar|Pool|Reports|Wing|Contact|Lock|Drive|Seats|Crew|Fleet|Hangar|Motor|Channel)') { continue }
    if ($Suite -eq 'Smoke' -and $id -notin @('LastWake','RadarWake','StudioPartsWake','StudioCityStrip','GardenWake','StreetStrip','Menu','StudioWake','LaneStrip','WindWake','PoolWake','ReportsStrip','WingWake','ContactWake','LockStrip','GroundWake','GlassWake','DriveStrip','SeatsWake','ToolsStrip','FrontWake','LobbyStrip','Reset','WalkStrip','WreckBlue','DistrictWake','CoverStrip','TourWake','DrainStrip','CablesStrip','SquadWake','MotorWake','ArenaWake','LayoutWake','LayoutBreakStrip')) { continue }
    if ($Suite -eq 'Loadouts' -and $id -notmatch '^(Last|Reloads|Glass|Tools|Wing|Lock|Drive|Seats|Arena|Crew|Fleet|Motor|Menu|Tour)') { continue }
    if ($Suite -eq 'Spawns' -and $id -notmatch '^(Pool|Layout|Wreck|Cables|NoCables|Walk|Drain|Front|Rally|Sky)') { continue }
    if ($Suite -eq 'Physics' -and $id -notmatch '^(Last|Garden|Radar|Wind|Damage|Wing|Contact|Drive|Seats|Tools|Motor|Cables|Drain|Cover|District|Channel|Surge)') { continue }
    if ($Suite -eq 'Sectors' -and $id -notmatch '^(Street|Garden|Pool|Ground|Layout|Wreck|Cables|NoCables|Drain|Front|Rally|Breach|Sky|Scout|Cover|District|Channel|Fleet|Tour)') { continue }
    if ($Suite -eq 'Matches' -and $id -notmatch '^(Breach|Conquest)') { continue }
    if ($Suite -eq 'Media' -and $id -notmatch '^(Menu|Lane(North|Garden|WakeA|StripA)$|(Last|Radar|Street|StudioParts|Garden|Studio|Wind|Lane|Pool|Reports|Ground|Glass|Seats|Drive|Tools|Wing|Lock|Contact)(Wake|Strip)$|WreckBlue|Walk(Wake|Strip)$|Scout|CablesStrip$|Cover(Wake|Strip)|DrainStrip$|Motor(Wake|Strip)$|Arena(Wake|Strip)|Layout(Wake|Strip|BreakWake|BreakStrip)|Hangar|Channel|Tour)') { continue }
    $width=1440
    $height=810
    if ($Suite -eq 'Media' -or $item.Value.Contains('-fine') -or $id -in @('LayoutWake','LayoutStrip','LayoutBreakWake','LayoutBreakStrip','DrainStrip','MotorWake','MotorStrip','ArenaWake','ArenaStrip','WalkWake','WalkStrip','Menu','MenuStrip')) { $width=1920; $height=1080 }
    $out = Join-Path $logs "$Label-$id.log"
    $arguments = "$($item.Value) -screen-fullscreen 0 -screen-width $width -screen-height $height -force-d3d11 -logFile `"$out`""
    if ($Suite -eq 'Media') { $arguments += $argsPhotos }
    elseif (!($Suite -eq 'Pico' -and $PicoShots -and $id -in 'PicoWake','PicoStrip')) { $arguments += ' -skipshots' }
    $p = Start-Process -FilePath $exe -WorkingDirectory $root -ArgumentList $arguments -WindowStyle Hidden -PassThru
    if (!$p.WaitForExit(480000)) {
        throw "$id 超时。请检查 $out 和后台测试进程 $($p.Id)"
    }
    $report = Get-Content -LiteralPath $out -Raw
    if ($Suite -eq 'Pico' -and ($report -notmatch '(?m)^S67_APK_MAP ' -or $report -notmatch '(?m)^S67_PICO_SIMULATION ')){
        Select-String -LiteralPath $out -Pattern '^FAIL |Exception|S67_DONE' | Select-Object -First 4 | ForEach-Object {$_.Line}
        throw "未完成 APK 头显模拟 $id"
    }
    if ($id -eq 'PicoCycle' -and ([regex]::Matches($report,'(?m)^S67_APK_MAP ').Count -ne 3 -or !$report.Contains('S67_PICO_SIMULATION map cycle'))){throw 'PICO 切图验证不完整'}
    $mark = [regex]::Match($report,'S67_DONE checks=(\d+) failures=0\b')
    if ($p.ExitCode -ne 0 -or !$mark.Success -or $report -match '(?m)^FAIL |Exception|Assertion failed|Shader error|InvalidOperation' -or ($item.Value.Contains('-s67-sim') -and !$report.Contains('S67_END winner='))) {
        $failed+=$id
        Write-Output "FAIL $id exit=$($p.ExitCode) log=$out"
        Select-String -LiteralPath $out -Pattern '^FAIL |Exception|S67_DONE' | Select-Object -First 4 | ForEach-Object {$_.Line}
        continue
    }
    $checks+=[int]$mark.Groups[1].Value
    $passed++
    Write-Output "PASS $id checks=$($mark.Groups[1].Value) exit=$($p.ExitCode)"
    Select-String -LiteralPath $out -Pattern 'S67_PICO_|S67_APK_MAP |S67_CRAFT |S67_STREET |S67_CITY |S67_LAST |S67_GARDEN |S67_RADAR |S67_WIND |S67_STUDIO |S67_LANES |S67_RALLY |S67_PATROL |S67_POOL |S67_REPORT |S67_END |S67_OCCUPANTS |S67_LEVEL |S67_WING |S67_LOCK |S67_TRAFFIC |S67_RENDER |S67_SEATS |S67_REGEN |S67_ARC |S67_TOOLS |S67_CHASSIS |S67_GRADE |S67_PROFILE |S67_CRACK |S67_DISTRICT |S67_SHIELD |S67_STRESS |S67_MOTOR |S67_HOIST |S67_KIT |S67_LAYOUT |S67_WRECK |S67_WRECK_PLAY ' | ForEach-Object {$_.Line}
}
Write-Output "S67_SUITE name=$Suite passed=$passed failed=$($failed.Count) checks=$checks"
if ($failed.Count -gt 0) { throw "未通过 $($failed -join ', ')" }
