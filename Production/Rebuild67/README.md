# 67 风云：威克岛、拉斯维加斯大道地图重制
两个重制版不引用旧 `Wake.v67` 或 `Strip.v67`。Blender 场景只用于私下测量地形、清点道路和设施、确定代表性地标范围；没有在仓库内放原 Blender、贴图、三角网格或私人存档。新地图以四分之一游戏单位的独立积木几何生成，碰撞、分级可见面、可破坏体、道路与战术图一并生成。
- 威克岛：重新采样海岸、山地与码头栈桥；新一号机库有贯通的中央通道和两侧维修夹层；北岸营区、雷达圆顶、储油罐、原沉船锚点的新船体及港口接驳独立制作。四条既有航母滑索仍经原中转平台，朝上次确认的原外岸角落落地，不重写用户线路。
- 拉斯维加斯大道：沿 Blender 的街区量测重搭；有新酒店、临街商铺、接待厅、天桥、庭院和公共摆设。保留突破 2B 在原锚点由既有金色礼堂代码生成；新地图不覆盖它的保留区，也不添加预置滑索。
- 两图共用的新型稳定支撑、门板碰撞与可切换楼门。楼顶、楼梯和地面支撑作为主体保留，普通门窗、家具及小型掩体可破坏。与新桥面相邻的矮栏杆可被载具清除，桥面仍保留。部分城外围高楼提供天际线，不是每一座都可入内。
- 不写入用户建造/地形改动/滑索存档。保留原项目的征服、突破据点和既有复活点接口，不从 Blender 导入复活数据。默认桌面选新地图；`-s67-legacy-maps` 临时读取原地图作为回滚路径。没有新增 PICO 专项。
## 复用和验证
生成工具依赖 Python、Numpy/SciPy/Pillow、zstd、C++17。务必将两份参考的测量临时文件留在仓库之外：在一处私有目录执行 `ReadBlendReference.py`，分别传入两份 Blender 文件，再用 `Pack.py` 的三个参数传入私有测量、重制包输出目录和私有画图目录。参考提取器通过二进制 SDNA 数据读取，不执行场景脚本，也不改写参考文件。包在 `Assets/Resources/Tide/Remade67`，分卷是可直接随 Git 下载的实际数据，不依赖上传新的 LFS 对象。
Windows 游戏重新构建后，在工程根运行：
```powershell
& '.\Windows\67风云.exe' -s67-remade -logFile Remade-Wake-Conquest.log
& '.\Windows\67风云.exe' -s67-remade -breach -logFile Remade-Wake-Breakthrough.log
& '.\Windows\67风云.exe' -s67-remade -strip -logFile Remade-Strip-Conquest.log
& '.\Windows\67风云.exe' -s67-remade -strip -breach -logFile Remade-Strip-Breakthrough.log
```
“实地预览”在重制地图的桥梁页仅观察，空格和“下一座桥”切换真实新桥面；不会进入旧版断桥演示。用 `-s67-tour`，追加 `-strip` 测拉斯维加斯；再分别追加 `-s67-legacy-maps` 验证旧地图原有桥梁演示。

离线：`dotnet run --project Production/Rebuild67/Checks -c Release -- . Assets/Resources/Tide/Remade67`。
离线测试使用生产包解压器与生产 V677 读取器。Windows/Unity 渲染与操作仍需实际玩家版验证。
