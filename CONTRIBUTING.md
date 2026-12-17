# 一起修改《67风云》

欢迎复现问题、调整地图和机制、改进手柄体验或提交文档。对于本项目有权授权的原创代码，你可以下载、修改，在 GitHub 的 Fork 中分享改动，并向本仓库提交 Pull Request。第三方组件、字体和外部素材按各自的使用条件处理。请只提交你有权公开的内容。

## 从副本开始

1. 在 [GioGio258/Storm67](https://github.com/GioGio258/Storm67) 右上角点 **Fork**，在自己的账号下创建副本。详见 [GitHub 的 Fork 指南](https://docs.github.com/zh/pull-requests/how-tos/work-with-forks/fork-a-repo)。
2. 安装 Git 与 [Git LFS](https://git-lfs.com/)。在下面命令中把 `YOUR-ACCOUNT` 换成你的 GitHub 用户名。
3. 新建分支后修改工程。使用 Unity 2022.3.62f3c1 打开根目录，场景为 `Assets/Scenes/67风云.unity`。可在 [工作日志](工作日志.md) 查阅 PC VR 的构建与模拟步骤。

```powershell
git lfs install
git clone https://github.com/YOUR-ACCOUNT/Storm67.git
cd Storm67
git remote add upstream https://github.com/GioGio258/Storm67.git
git lfs pull
git lfs fsck
git switch -c my-change
```

两张地图位于 `Assets/StreamingAssets`。`Wake.v67` 为 49,891,761 字节，`Strip.v67` 为 173,921,523 字节。若只得到一百多字节的指针文件，请运行 `git lfs pull`，或从 [Releases](https://github.com/GioGio258/Storm67/releases) 下载带地图的 Source 压缩包。直接解压该包也可以在本地编辑。

## 提交改动

- 新增或移动 Unity 资源时，请一并提交对应的 `.meta` 文件。更改代码和配置时，优先编辑根目录的版本。构建时 `Logs` 中的副本会重新生成。
- 普通 Windows 和 PC VR 共用 `Assets/Scripts`。电脑串流的专用脚本位于 `Production/PCVR`，一体机脚本位于 `Production/Pico`。模型库在 `Art/67风云.blend`。
- 如果能运行，请说明测试了哪张地图、哪个模式和什么操作。请区分键鼠模拟、OpenXR 模拟和实体头显实测。只有文档修改时，说明校对过的内容即可。
- 提交前用 `git status` 和 `git diff --staged` 复核文件。不要提交设备标识、密钥、用户存档、构建缓存或本机临时文件。

```powershell
git add -p
git diff --staged
git commit -m "说明这次修改"
git push -u origin my-change
```

新增文件需另用 `git add 文件路径` 加入暂存区。推送后在 GitHub 选择 **Compare & pull request**，目标选择 `GioGio258/Storm67` 的 `main` 分支。维护者审核后可将改动合并。也可以直接在 [Issues](https://github.com/GioGio258/Storm67/issues) 描述问题。
