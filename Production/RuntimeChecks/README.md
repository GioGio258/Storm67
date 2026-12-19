# 运行优化检查

此目录仅用于测试，不会打进游戏。基准为本次重修的两张 V677 地图。离线和实机检查分别覆盖数据与运行表现。

## 1. 不开 Unity 的数据回归

在工程根目录使用 .NET 8 SDK，确保已取得 Git LFS 中的两张地图：

```powershell
git lfs pull
dotnet run -c Release --project Production/RuntimeChecks
# 只校验地图及建筑数据
dotnet run -c Release --project Production/RuntimeChecks -p:MapOnly=true -- Assets/StreamingAssets
```

如果地图在其他目录，可在命令末尾追加 `-- "D:\路径\StreamingAssets"`。不需要额外 NuGet 包。测试会完整读取原始地图用于比较，内存占用**不是**游戏内存。若修改了地图，原始文件的 SHA-256 校验会按设计失败。

- 直接编译游戏使用的 `SectorReader67`、`CostBuckets67` 和 `FrameGlyphs67`。
- 每张地图先检查版本散列和已清空的编号楼记录，再在文件流与不可回退短读流两种方式下检查高度、地表、图集、分块、LOD、面片顺序、碰撞数据、体素段与尾数据。另测错误输入、旧尾格式、超大块及恰好填满一页的情况。
- 用固定种子生成 64 张 305 × 239 网格，比较整数桶队列和 .NET 优先队列算出的每格代价。覆盖重复起点、降权、平局、障碍、非对称边、扩容及复用 A* 暂存区。此项不模拟场景中的物理采样和玩家行为。
- 构造两条威克岛旧槽位的**自定义测试路线**，按约 0.25 游戏单位检查双端干地、沿线净空及地图静态碰撞。还通过合成水域回归两岸乘索、两段串联、双向、删一条不影响另一条、阵营边界、短途步行和 5,760 个独立参考代价。
- 验证 21、60、120 Hz 下的 30 秒撤离与普通越界、两队遮罩编码、游泳装备限制、滑索挂接和乘坐判定、潜水深度及换气边界。
- 以正式音效生成器验证 98 个事件在威克岛、城区及缺少拟音时的覆盖；核对峰值、近远版本、交替样本、循环边界与素材缺失回退。试听、空间声像和主机扬声器表现留给 Unity 实跑。
- HUD 验证重复字符去重、字序变化、空帧清理、复用与扩容。字体本身、材质和屏幕输出要在 Unity 中核对。

输出中的 `stagingBytes` 只指一个面片上传数组：旧值用旧版数组长度表达式与原地图字节数计算，新值取本轮最大的上传数组容量。它不含其余读取缓冲、常驻数据、显存或驱动开销。单个自制分块超过页长时，会扩容到能容纳这一整个分块及其全部 LOD。

## 2. Unity 与 Windows 游戏复测

用 Unity 2022.3.62f3c1 打开工程副本，在 `Assets/Scenes/67风云.unity` 按 Play。要复测 EXE，请先通过“67风云 → 构建 Windows x64”重新生成 `Windows/67风云.exe`。不要用之前下载的成品判断补丁效果。

1. 固定翼选 3 号位，按住右键；游戏中确认金色标记和小地图。松开、切换槽位、用完库存后不应残留。视野外和无可用落点时不应把屏幕中心当作落点。确认单发和补给逻辑仍然生效。
2. 进入游戏设置切换帧率上限；返回并重新启动检查保存。F9 开关应响应，P 隐藏 HUD 时读数也隐藏。用“恢复默认”检查回到 120。
3. 两图分别试走、破坏多处街区、切换远近距离与画质。检查地表、建筑、导航、中文字体、海面与雨后街面反射。横向和纵向调整窗口大小，检查闪帧与卡顿。反复切图，用 Profiler 看 GC Alloc、主线程耗时与资源回收。
4. 仅在一次性副本中测试缺图恢复：暂时移开一张地图，开始游戏，确认可切图；把文件原样放回后重试。不要更改正式工程中的 LFS 文件。
5. 重新构建后，用 PowerShell 7.2+ 在项目根目录执行已有自动化：

```powershell
pwsh -File Production/Test67.ps1 -Suite Smoke -Label OptSmoke
pwsh -File Production/Test67.ps1 -Suite Vehicles -Label OptVehicles
```

Smoke 包含菜单、场景和固定翼用例，Vehicles 包含两图和不同模拟频率的固定翼复测。查看 Logs 和最终 `S67_SUITE` 汇总。单项可直接运行 `Windows\67风云.exe -s67-menu`、`-s67-wing`、`-s67-wing -strip`。检查两图性能时，用同一硬件、相同画质和窗口设置分别运行 `-s67-bench -full -skipshots` 与附加 `-strip` 的场景，按需加 `-squall`。只比较同条件、预热后的多次样本。不要从数组容量或离线编译推导 FPS。


## 3. 突破与新动作专项验收

在 Windows 重新构建后，运行 EXE 并指定独立日志（把文件名改成你方便区分的名字）。例如：

```powershell
& '.\Windows\67风云.exe' -s67-pool -breach -logFile Breakthrough-Wake.log
& '.\Windows\67风云.exe' -s67-pool -breach -strip -amber -logFile Breakthrough-Strip.log
& '.\Windows\67风云.exe' -s67-cables -customroutes -quick -logFile WakeRopes.log
& '.\Windows\67风云.exe' -s67-cables -strip -quick -logFile CityRopes.log
& '.\Windows\67风云.exe' -s67-sea -logFile Dive.log
& '.\Windows\67风云.exe' -s67-reloads -logFile ReloadAndBlade.log
```

- **突破**：两个阵营各跑一回。检查防区推进那帧的主线程和纹理上传；迁出黑区清空撤离计时；停留到期强制重新部署。记录两队地面、空中和水面载具真正复活的位置；不要把旧空车的位置当作复活点。
- **滑索与潜水**：另运行一次 `-s67-cables`（不带 `-customroutes`）确认之前移除的横跨中岛自定义样例仍不预置（四条航母线另见下方）。带 `-customroutes` 会注入隔离的两条合成方案，不读取正常存档；检查删除/撤销/重做、四端起乘、滑行开火，以及机器人不用下水即可从两岸到中岛（日志 `S67_BOTCABLE`）。用自己的方案时先备份，再确认旧坐标保留、编辑器点线选择、保存后载入。
- **战斗声画**：运行 `& '.\Windows\67风云.exe' -s67-seats -logFile AudioAndRounds.log`。查看 `S67_SOUND`、机枪微闪、各类在途模型及陶氏红尾光；补做夜间/精细和低画质对比。实听第一人称连发、远处枪声、换弹、机枪和炮声有无明显区别；暂停与切图后检查环境循环。
- **表现**：在不同视距查看所有换弹动作、SVCh 的两种模型与爪刀钩圈。按三档画质和雨天/晴天对比水上、雾带边缘和水下面；低画质仍保留水下颜色，不启用新的空气雾层。PICO 和 PC VR 必须用实机单独检查。


## 4. 小队指挥与战后简报

离线用正式指令状态、集结路径、事件表和近邻索引测边界。检查指向身后时不会产生指令、据点夺取转固守、保护区/水域被排除、销毁旧路径、事件表覆盖最早记录；逐次核对 118,336 个可达性结果和 23,040 次邻居查询。候选数量来自合成分布，不是实机 FPS。

Windows 在 Unity 重新构建后，从工程根目录运行：

```powershell
& '.\Windows\67风云.exe' -s67-squad -full -logFile SquadWake.log
& '.\Windows\67风云.exe' -s67-squad -strip -breach -amber -logFile SquadStrip.log
```

检查 `S67_SQUAD`：用真实战术地图按钮发起/取消集结，队员经干地靠拢，再点选据点。结算检查「完整战绩」与「战后简报」往返；手动对照 **B** 和 PICO 地图按钮、附近人机被击倒或乘载具时的队员状态。另测狭门、救援、连续画面切换与 **P** 隐藏 HUD。旧 Windows EXE 不包含这些入口。


## 5. 前线、天气、兵种配备

离线 .NET 测试还检查原版西岸高度、近岸干地候选、前线原地兜圈与复活边界、不同帧率的 X 长按、3 颗地雷和 3 发烟雾弹的独立库存、信标队伍权限和连续天气。离线地形不能代替 Unity 的真实胶囊、碰撞体、镜头、动效。

重新构建 Windows 后从项目根目录运行：

```powershell
& '.\Windows\67风云.exe' -s67-kits -logFile FieldKits-Wake.log
& '.\Windows\67风云.exe' -s67-kits -strip -logFile FieldKits-Strip.log
& '.\Windows\67风云.exe' -s67-weather-editor -strip -logFile Weather-Studio.log
& '.\Windows\67风云.exe' -s67-pool -strip -breach -amber -logFile Strip-FrontPads.log
& '.\Windows\67风云.exe' -s67-cables -carrier -logFile Wake-Carrier.log
```

- 两图按实际输入手测四兵种短按 / 长按 X，切换第四槽、无人设备的两种鼠标操作、E 返回，检查退出再接管不会补弹。已有自动化从游戏场景运行同一套输入处理、游玩逻辑与装置碰撞。
- 核对城区双方每次推进后的复活点，空车不瞬移；若旧车位变成黑区，待合法泊位确认才恢复。威克岛测试所有防区的逼仄道路以及西航母两条第二段实际落地。
- 用不同本地方案验证两地图天气互不改写，切图/撤销/重置恢复目标，不出现局内天气轮播文字。本次不验证 PICO 实机遥控。

## 6. 室内通行、承重与桥栏

先用 Git LFS 拉取两张完整地图。在项目根目录运行离线测试。

```powershell
pwsh -File Production/Map67.ps1 -Stage Check
dotnet run --project Production/PointRepairs/Tests -c Release -- Assets/StreamingAssets
dotnet run --project Production/SprintSlideChecks -c Release -- Assets/StreamingAssets/Wake.v67
```

地图检查会核对分组与文件散列。门窗测试对照立柱和开口覆盖前后的体素、碰撞、模式和自定义冲突。动作与承重测试包含跨块承重、连续开洞、底部挖空、对角接触、步频及动作衔接。地图与模式的范围见[通行与承重清单](../Architecture67.md)。

### Windows 实机复测

在项目根目录对最新的 Windows 成品执行。各组顺序运行，每次执行结束后检查退出码和日志中的 `S67_DONE`。

```powershell
$null = New-Item -ItemType Directory -Force -Path '.\Logs'
$exe = (Resolve-Path '.\Windows\67风云.exe').Path
function Invoke-Storm67Check([string]$name, [string]$options) {
    $args67 = "-screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile `"$PWD\Logs\$name.log`" $options"
    $run = Start-Process -FilePath $exe -ArgumentList $args67 -WorkingDirectory "$PWD\Windows" -WindowStyle Hidden -Wait -PassThru
    if ($run.ExitCode -ne 0 -or !(Select-String -Path ".\Logs\$name.log" -Pattern 'S67_DONE .*failures=0\b')) { throw $name }
}
foreach ($map in 'Wake','Strip') {
    $area = if ($map -eq 'Wake') { '' } else { '-strip' }
    foreach ($mode in 'Conquest','Breach') {
        $variant = if ($mode -eq 'Breach') { '-breach' } else { '' }
        Invoke-Storm67Check "$map$mode-Walks" "-s67-architecture -passages -skipshots $area $variant"
        Invoke-Storm67Check "$map$mode-Check" "-s67-architecture -bearingscan -skipshots $area $variant"
        Invoke-Storm67Check "$map$mode-Routes" "-s67-routes -skipshots $area $variant"
        Invoke-Storm67Check "$map$mode-Cover" "-s67-cover -skipshots $area $variant"
    }
    Invoke-Storm67Check "$map-Rooms" "-s67-architecture -districts -skipshots $area"
    Invoke-Storm67Check "$map-Supports" "-s67-architecture -supports -fine $area"
    Invoke-Storm67Check "$map-Edits" "-s67-studio -cityparts -skipshots $area"
}
Invoke-Storm67Check 'Hotel' '-s67-architecture -strip -breach -lobbies -skipshots'
Invoke-Storm67Check 'Wake-Deck' '-s67-cables -carrier -skipshots'
Invoke-Storm67Check 'Wake-Deck-Breach' '-s67-cables -carrier -breach -skipshots'
Invoke-Storm67Check 'Legs' '-s67-sprint -legviews -fine'
Invoke-Storm67Check 'Sprint' '-s67-sprint -skipshots'
Invoke-Storm67Check 'Wake-Controls' '-s67-drive -grips -fine'
Invoke-Storm67Check 'Strip-Controls' '-s67-drive -grips -strip -fine'
# 以下两项用于安装了 LocalBody67.pack 的机器。后一项写入 600 帧。
Invoke-Storm67Check 'Actors' '-s67-sprint -legviews -expectbody -fine'
Invoke-Storm67Check 'Field' '-s67-sprint -fieldview -expectbody -fine'
```

在成品目录上一级的 `Captures` 下核对四份 `.bearing` 文件。各快照记录装载后的地形、全体可玩建筑层、当局门窗和固定框架。使用安装了 NumPy、SciPy、Numba 和 Pillow 的 Python 复算连通分量。

```powershell
$files = foreach ($name in 'WakeConquest','WakeBreach','StripConquest','StripBreach') {
    (Get-Item -LiteralPath ".\Captures\$name.bearing" -ErrorAction Stop).FullName
}
python Art/Bearing67.py @files
if ($LASTEXITCODE) { throw '发现无支撑结构或快照无效' }
```

- `S67_WALKS` 用角色控制器按两个方向过门、走廊和楼梯。`S67_PASSAGES` 另以 18 厘米以内的间距检查脚下地面与站立净空。征服 A、D 和突破 1A、2B 用同一建筑，再执行 `-lobbies` 检查。用 `S67_ARCH_DISTRICT` 查看该局各分区实际启用的房间。
- `S67_BEARING` 测试威克岛西港仓库和城区双柱招牌。只破坏下部，局部受损时应保留上层，断开最后的支撑后上层射线命中数应归零。`S67_SETTLED` 核对撞击、二次破裂、刚体回收与落地掩体。每块残骸需要有支撑，后续爆炸仍能将其击碎。桥栏可分段碾断，威克岛桥面保留，城区天桥可修复。
- `S67_SKIN` 对本地五套角色比对真实蒙皮顶点、鞋底和墙面。`S67_FOOT`、`S67_LEGS` 覆盖墙前跑动、台阶、蹲伏、滑铲姿态和腿长约束。使用 `-stockarms` 时检查公开版的曲面手套和作战服。
- 安装了原模后，`-expectbody` 会在未加载五套角色时报告失败。检查 `S67_RIG Blender`、五条 `S67_GAIT` 与 `Gait0000.png` 到 `Gait0599.png`。每套角色各 120 帧，以每秒 30 帧回放。驾驶检查覆盖两张地图的不同驾驶位。
- 在真实对局中还可从雷达站四个方向进入大厅，走东侧楼梯到屋顶，或从北岸游到 1B。两种模式都应看不到后加编号楼，断柱后应能穿过原楼板的高度。

### 北岸营房复查

```powershell
& '.\Windows\67风云.exe' -s67-architecture -passages -camp -fine -logFile Camp.log
& '.\Windows\67风云.exe' -s67-architecture -passages -camp -breach -skipshots -logFile CampBreach.log
```

- `S67_CAMP_TRACES` 应记录 32 处走廊房门、6 座楼梯及 2,938 个墙面和屋顶接合处采样点。另对三栋楼逐层检查 12 处屋顶碰撞标高。两种模式的 `S67_WALKS` 各含 232 次单向行走，覆盖原有威克岛路线和营房两层的主廊、侧道、房门与楼梯。检查 `S67_DONE` 是否为零失败。
- 试走从征服 B 或突破 2A 的院子出发，沿青色地毯两侧的门进入西营房。检查窗边隔墙没有直通天花板的缝，楼梯口能从侧面转出，普通弹一发击碎目标窗。`S67_CAMP_IMPACT` 检查玩家和人机射击，并复核枪击和爆炸后隔墙的渲染与碰撞。使用 `-s67-walk` 核对出生视角。
- 追加 `-allpanes` 逐扇试射三栋楼的全部 110 扇窗，查找 `S67_PANES` 确认一发命中数为 110。`S67_CAMP_TRACES` 同时检查 120 段固定隔墙与门楣。
- 追加 `-campfilm` 可以按每秒 30 帧记录从庭院到二楼宿舍的 600 帧画面。保留足够磁盘空间并移除 `-skipshots` 才会写入图片。

### 北岸道路与征服开局

```powershell
& '.\Windows\67风云.exe' -s67-street -skipshots -logFile Street.log
& '.\Windows\67风云.exe' -s67-drive -northroad -fine -logFile DriveNorth.log
& '.\Windows\67风云.exe' -s67-routes -logFile WakeStart.log
& '.\Windows\67风云.exe' -s67-routes -strip -logFile StripStart.log
```

- `S67_NORTH_GRID` 检查标注路线是否连通、是否有额外支路、据点和营房底下是否为草地。街区检查可加 `-breach` 复核突破 2A。
- `S67_NORTH_DRIVE` 用油门和转向控制坦克、装甲车沿相反方向通过南侧直道和东南弯道。观察 `blocked`、`offRoad` 和 `crushed` 是否均为零。加 `-coarsetick` 或 `-fasttick` 检查不同帧率。
- `S67_NEUTRAL` 记录部署时的据点数和控制数。威克岛 7 个、拉斯维加斯 5 个，控制数均为 0/0。追加 `-amber` 从另一队验证。另用 `-s67-wreck` 实测从抢占至重新部署，用 `-s67-rally` 核对反攻集结条件。

### 破窗、爪子刀与共享地图

在游戏目录运行以下命令，每个测试独立启动一次。日志末尾应有 `S67_DONE` 且 `failures=0`。地图检查默认威克岛征服，加 `-strip` 进城区，加 `-breach` 切到突破。

```powershell
& '.\67风云.exe' -s67-architecture -paneactions -skipshots -logFile Windows.log
& '.\67风云.exe' -s67-arms -blade -fine -logFile Blade.log
& '.\67风云.exe' -s67-architecture -strip -passages -skipshots -logFile Walk.log
& '.\67风云.exe' -s67-architecture -strip -lobbies -fine -logFile Hotels.log
& '.\67风云.exe' -s67-drive -rotorbays -skipshots -logFile Rotor.log
& '.\67风云.exe' -s67-studio -switchlab -skipshots -logFile Editor.log
& '.\67风云.exe' -s67-cables -vertical -fine -logFile Lift.log
```

- `S67_EDGE` 和 `S67_WINDOW` 记录挥刀接触、破片手雷及烟雾弹越过玻璃的距离、反弹次数与引信。分别检查窗前的实墙和穿窗后的第二次接触。检查原生体素窗和独立建筑的玻璃时也使用实景碰撞体。威克岛加 `-throwfilm` 在正常帧循环内录制两次投掷，`S67_THROW` 核对破窗后直至爆炸或起烟的时刻。
- `-s67-architecture -paneactions -allpanes -skipshots` 逐窗检查破片手雷。分别加 `-cut` 或 `-smoke` 检查快速出刀和烟雾弹，可搭配 `-strip` 和 `-breach`。`S67_MATRIX` 记录贴窗、斜角和正反面数。每扇窗只应结算一次，投掷步长轮换 21、32、60、120 Hz。挥刀专项将出刀计时推进至接触帧，完整动作时序由默认测试和录像另验。`S67_REVEALS` 检查每扇窗两面各 25 条射线，1.75 米内不应残留原图墙面。
- `S67_BLADE_TRIAL` 记录检视帧数、食指与指环偏差、单帧转角和位移。同时试按 F、长按 F、再次检视、攻击打断和换枪。加 `-stockarms` 强制使用公开资源。有本地角色和刀具时可用 `-expectpack`。加 `-bladefilm` 录制 420 帧和同长音轨。
- `S67_HOTEL_WALKS` 检查酒店、东塔和五间街铺的双向步行。`S67_OLYMPUS_QA` 核对单发碎窗数、陈设破坏和隔墙碰撞。另测两种模式下的穹顶礼堂、AI 入口和室内占点。
- `-rotorbays` 检查双方待命武直及驾驶、起飞和补位。`-switchlab` 可从两图任一模式开始，检查工具、镜头、旗点、保存和试玩。`-vertical` 检查升降索上下行、换向和端点净空。

### 击杀反馈

桌面重新构建后，用 `& '.\Windows\67风云.exe' -s67-kill-icons -logFile KillIcons.log` 检查。练习会走游戏原有的单兵命中与载具损伤入口，并捕获正常 HUD。普通命中不显示击杀图标，普通击杀显示白骷髅，爆头终结显示红骷髅，摧毁载具先显示齿轮，再对确实随车被击杀的敌方乘员逐个显示白骷髅；空车只有齿轮。同帧多车、普通连杀按事件顺序显示，离开对局后不留图标。图标不改变伤害、计分或救援。离线可核对三种图案、颜色、头部反馈判定和同帧多个事件，不能替代实机渲染检查。

### 第一人称换弹与拉栓

重新构建后，用 `& '.\Windows\67风云.exe' -s67-reloads -logFile ReloadsAndBolt.log`。检查十种换件式模型先退出旧件、有短暂空位、左手带着新件入位；另看左轮转鼓和管式霰弹枪弹块。MRAD 要验证一次开火后及一次空仓换弹收尾，并试切枪取消、第一/第三人称切回。预置场景调用实际游戏开火、换弹和进度控制。离线以四种帧频采样相位，只验证绘制逻辑和状态，不替代实机动作观感。

## 瞄准灵敏度、主界面雨声、载具残血冒烟

```powershell
& '.\Windows\67风云.exe' -s67-polish -logFile Presentation-Wake.log
& '.\Windows\67风云.exe' -s67-polish -strip -logFile Presentation-Strip.log
```

从主界面启动检查，然后进入对局，验证同一雨强下的独立音量、开镜首帧和松开首帧的镜头速度、载具雨中受损冒烟、维修停止和爆炸后不留伤害烟。正常试玩时可额外检查固定翼观察镜和侦察无人机右键放大。


## 第一人称实体、开镜拉栓与六发左轮

```powershell
& '.\Windows\67风云.exe' -s67-reloads -logFile FirstPerson-Wake.log
& '.\Windows\67风云.exe' -s67-reloads -strip -low -logFile FirstPerson-Strip-Low.log
```

先在雨中低头、抬头及切换第三人称，检查枪、袖口、身体和显隐；再以 MRAD 按住右键射击，确认拉栓不改变开镜 FOV、镜框右下提示能看到、未拉完不能再射，末发也是先拉栓再换弹；最后使用左轮检查初装六发、备弹 24 发与换弹后回到准星位，确认手臂未挡住中心视野。

用 `& '.\Windows\67风云.exe' -s67-report -logFile Recognition.log` 验证头顶红点：标记敌兵后移入、移开准心并开镜。相机转动或变焦会正常改变投影，只有描边样式、大小随准心识别变动；同一投影视角下红点中心不应跳动，蹲下时应随头部降低。


## 桌面滑铲、侧键奔跑与局内雨声

纯规则检查：`dotnet run -c Release --project Production/SprintSlideChecks`。

```powershell
& '.\Windows\67风云.exe' -s67-sprint -logFile Sprint.log
& '.\Windows\67风云.exe' -s67-polish -logFile RainMix.log
```

正常局里分别用 C、左 Ctrl 在走路及奔跑中试；滑铲遇墙或离开地面应停止。奔跑起跳后在空中轻点 C 或左 Ctrl 应在第一次落地时滑铲，走路起跳或松开 W 则不能接滑铲。固定翼向上/向下滚轮只在 1、2 号位之间切换；按 3 进入 3 号位后，向下回到 1，向上回到 2。按住 W 时轻点鼠标侧键 4 或 Shift，松开奔跑键应继续奔跑；松开 W 再按 W 不应自动恢复奔跑。暂停、上车或阵亡应清掉锁存。雨声回归按同一雨强对照主界面与局内音量，不更动配乐文件或音量。


## 突破回夺、开发者视角与腿部动作

```powershell
& '.\Windows\67风云.exe' -s67-routes -breach -logFile SiteRecapture.log
& '.\Windows\67风云.exe' -s67-studio -logFile StudioGestures.log
& '.\Windows\67风云.exe' -s67-sprint -logFile LegMotion.log
```

先占 A 再让防守方拿回 A；B 有防守方在圈内时不推进。两点均满且无人争夺才推进，之前的旗点不再重开，黑区换防照常。编辑器检查高处按 Ctrl 能降至表面附近，从不同角度用中键绕地面或建筑；矩形、圆形、套索加减选后批改两栋，撤销一次应恢复两栋。按 V 从第三人称观察站立、后退、跑动、蹲姿、跳起和滑铲，再切回第一人称低头复核；有本地人物素材包时额外观察其专用腿部模型。不以 API 编译代替画面验证。

## 威克岛完整据点和突破海上接驳
- **征服**：A–G 显示与参考图一致，雷达阵地和西港船坞复用现行突破中的本地图区域；旧自定义据点键仍按物理位置映射。**突破**：参考数据的 CP-04 没有占领区边界，不新增幽灵旗点。
- 桌面重新构建后，用 `& '.\Windows\67风云.exe' -s67-routes -logFile WakeFlags.log` 检查征服的七个占领区。用 `& '.\Windows\67风云.exe' -s67-cables -carrier -breach -logFile WakeOuterShore.log` 检查双方两条外岸落点的胶囊净空、边界、双向搭乘和机器人接驳。
- 从威克岛主界面打开设置、自定义对局、指南和履历，再分别打开对局中的设置及开发者模式；`-s67-polish` 覆盖实际菜单路由。普通菜单雨床、雨天风声增量与雷声使用轻量增益，配乐素材、两声道淡入淡出及局内天气不改。
- 离线可以从项目根运行 `dotnet run -c Release --project Production/SprintSlideChecks`，也可在 `--` 后指定原始 Wake.v67 路径。地形与载具甲板数据真实，但这项检查不代替 Unity 碰撞、人物走位与实际试听。


## 医疗预充、焊枪与 M87A1 外观

```powershell
& '.\Windows\67风云.exe' -s67-arena -logFile SupportTools.log
& '.\Windows\67风云.exe' -s67-kits -logFile RoverTools.log
& '.\Windows\67风云.exe' -s67-arms -logFile CedarView.log
```

验证医疗兵装备 3：救援前面向空处长按左键至满，松开应保留满电。对准倒地队友点按应只救一次、满电回 100；重新装备后直接点按回 50。对准敌兵时才可放电伤害。工程分别从手持焊枪、无人车左键攻击近处敌兵，并通过既有车辆用例复核友方维修。查看突击长按 X 时的一人称和三人称姿势，确认已替换投掷轨迹。

如 Windows 安装了可选本地人物/枪械包，在菜单选 M87A1 检查较长的前段模型不再悬在下方；同样检查局内第一人称和第三人称。校正只在测到两件显示几何错列时启用，可查看 `S67_CEDAR` 的诊断。不修改命中或原素材。


## 桌面滑铲静音与动作连续性

用 `dotnet run -c Release --project Production/SprintSlideChecks -- Assets/StreamingAssets/Wake.v67 leg-projection.svg` 运行 21–144 Hz 的离线侧视采样并生成骨架示意（不是实机截图）。实机用 `& '.\Windows\67风云.exe' -s67-sprint -logFile QuietSlide.log` 复核地面滑铲、跑跳接滑铲和普通重落地声。按 V 切第三人称，看跑到跳、落地、滑铲起身、站蹲切换；第一人称看脚部。如果启用了本地人物包，逐个更换角色复核起步、循环回绕和镜头切换。


## 运营地图、试走、交通与遥控配备

```powershell
& '.\Windows\67风云.exe' -s67-walk -logFile FreeWalk.log
& '.\Windows\67风云.exe' -s67-routes -breach -logFile AttackSpawn.log
& '.\Windows\67风云.exe' -s67-cables -carrier -breach -logFile StraightCarrier.log
& '.\Windows\67风云.exe' -s67-architecture -logFile SiteHouses.log
& '.\Windows\67风云.exe' -s67-architecture -strip -breach -logFile VegasHouses.log
& '.\Windows\67风云.exe' -s67-wing -logFile MapFleet.log
& '.\Windows\67风云.exe' -s67-kits -logFile RemoteKits.log
```

- `S67_SITE_HOUSES` 记录每个地图／模式实际成功放置的新楼与门数。原生楼、先前已经布置的原生内装和 Vegas 的 2B 主体保留；除原先设计为开放的地点外，也会跳过无法不碰原生结构、门前通行、据点落脚或玩家工程的地块。旧编号据点岗楼不再出现；地图外景独立的原生地标标牌不属此规则。
- E 开关门。关闭时挡住通过路线、开启后同一个碰撞跟随门板移开；人或载具卡在门口时关闭会取消。测试进门、上楼、开窗、可破坏物和坡地接地。
- 试走在实体地图外缘停止，不响越界告警；走到原黑区不倒计时。步兵仍换弹和等待冷却，遥控雷保留三颗活跃上限，离开试走后数量回到正式规则。
- 滑索回归用两端连线校验默认航母航线，并比较可视轨迹、乘员和 bot 用的同一条线。在有本地地形改动导致默认直线过不去时，允许旧逻辑找安全替代，日志为 `S67_CABLE_OBSTRUCTED_STRAIGHT`；不改自定义索的端点或形状。右键开镜、1/2 或滚轮切枪不应自动放手。
- 自动生成的坦克、装甲和小摩托配额只计算地图车辆。摩托第三人称应看见前后两个座位和各自乘员；在威克岛舰上部署玩家飞机，起飞前等候无操作时不应被自动发射。
- 验证两个遥控器在宽屏和 4:3 下都不挡准心，实物投放和远控仍用原来的实体；焊枪扣血显示与实际差值一致，友方载具回满时只给一次维修奖励。

慢速碾压：两张地图分别用 `-s67-drive`（可选 `-fasttick` / `-coarsetick`）检查停住不拆、连续两个路边小障碍均可慢慢推开、主体墙仍拦车；用 `-s67-architecture` 检查从静止推动命中护栏后单段碰撞移除且桥面完好。

拉斯维加斯大厅按 F7 或点「试走突破 2B」会加载此次指定的突破场景并直接进入穹顶礼堂；普通 7 仍用当前地图和模式。使用 `-s67-architecture -lobbies -strip -breach` 可复测正式生成、视图、连通和试走入口。

本轮桌面实机入口：
- `-s67-cables -carrier -breach -quick`：四条航母路线两段均为直线，可以从地面挂索、经过净空、正常下索并在上岸后继续行动。固定索端与站位的垂直差最多 0.44 游戏单位，中转台可步行接驳；日志 S67_NAVAL_CLEARANCE 记录挡路树木处理，其他树木及自定义索不动。
- `-s67-ground`（再单独加 `-strip`）：对比地面配色、下雨和远近细节，检查威克岛西港原地面/体素接缝以及 Vegas 贴墙尖脊。Vegas 修补应用于原 V67 高度场，报告 `S67_TERRAIN_SPIKES`；不会写入地图文件。
- `-s67-walk`（再单独加 `-strip`）：各载具试走按 V 对比乘员和驾驶位，角色原型与可选本地模型分别看低头和下蹲。摩托测试只核撞建筑，慢贴或擦边不应持续掉血。

主菜单武器构图：用 `-s67-menu -portrait` 跑实际主菜单角色预览，手动调整兵种或瞄具也使用同一套测量；加 `-stockarms` 可检查无可选模型包的回退，加 `-photos` 保存菜单照片。回归覆盖 12 件枪械和 4:3 / 16:9 / 21:9。
