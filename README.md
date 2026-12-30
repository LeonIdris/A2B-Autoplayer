# A=B Autoplayer

让《A=B》自己写程序过关。可以从第一关一路跑到最后，也可以打开一道题，看它根据输入输出样例生成替换规则，再交给游戏判题。另有一个独立模式会玩「盘古计划」。

**[下载 Windows 64 位安装器（EXE）](https://github.com/LeonIdris/A2B-Autoplayer/releases/download/v0.6.1/A2B-Autoplayer-Setup.exe)**　·　[手动安装包（ZIP）](https://github.com/LeonIdris/A2B-Autoplayer/releases/download/v0.6.1/A2B-Autoplayer-0.6.1-win64.zip)　·　[详细说明](https://github.com/LeonIdris/A2B-Autoplayer/blob/main/使用说明.md)

1. 关闭 A=B，双击下载的 **A2B-Autoplayer-Setup.exe**。不需要解压或下载源码。
2. 确认安装器找到的游戏目录，点「确定」安装。没找到时，在 Steam 库右键 A=B → 管理 → 浏览本地文件，在安装器里选中该目录的 A2B.exe。
3. 从 Steam 启动游戏，点击 **主线 · 从头开始**。看不到浮窗就按 **F8**。想从中途开始，先进入关卡，再点「主线 · 从当前关」。

安装器未做代码签名。可在 [发布页](https://github.com/LeonIdris/A2B-Autoplayer/releases/tag/v0.6.1) 查看校验文件或改用 ZIP。已有 BepInEx 5 时仅安装插件。再次运行安装器可更新或卸载，原插件会备份。卸载保留存档、设置和加载器。

**建议先备份 A2B_Data/save。** 自动解题会保存进度，可能解锁 Steam 成就。

| 模式 | 用途 |
| --- | --- |
| 主线 | 从头或从当前关开始。优先用方案 3，冲突时尝试方案 2。两者都有不同代码就停止。 |
| 全成就 | 根据 Steam 和本地存档补进度。Steam 确认 18/18 后停止。 |
| 盘古计划 | 根据当局骰子和卡牌决策，尝试在获胜的同一局达到 40 分。每次最多 80 局。 |

运行时请勿手动编辑或切换方案。要卸载插件，关闭游戏并移走 BepInEx/plugins/Autoplayer.dll。

## 它是怎么解题的

求解器在本地运行，无需模型或 API。它从样例提取规律，用人工设计的算法模板组合、枚举和压缩候选程序。前面的步骤找不到解时，才会启动束搜索。深搜开关把每轮保留的候选数从 10 提高到 48。它不会自动开启，也不保证找到最短解。

开发期间，主线实测通过 47 关并达到全部行数挑战，Steam 实测解锁 18 项成就。盘古计划有随机性，工坊题目也可能超出求解器的能力。0.6.1 主要调整了深搜开关，完整通关记录来自此前版本。

## 从源码编译

需要 Windows、游戏本体、[BepInEx 5.4.23.6 x64](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.6) 和 .NET Framework 4 的 C# 编译器。把下面的路径改成已安装 BepInEx 的游戏目录，在仓库根目录运行 PowerShell。

~~~powershell
$game = "C:\Games\A2B"
.\src\build.ps1 -Game $game
.\src\test.ps1 -Game $game
~~~

生成的 Autoplayer.dll 位于当前目录。测试脚本读取本机游戏题目。Smoke 编译选项仅用于隔离副本，会自动运行并退出，请勿用于正式存档。

完整包附带 BepInEx 及其许可文件。仓库不包含游戏本体、关卡数据或玩家存档。

安装器源码在 installer 目录。用 installer/build.ps1 -Zip 指定发布页中的完整 win64.zip 即可构建。

## 许可协议

[MIT](LICENSE) 仅适用于 LeonIdris 有权独立授权的原创代码和文档。游戏内容、BepInEx 及其他第三方组件仍受各自的许可条款约束。
