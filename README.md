# CourtX 5v5 · 半场战术练习

先在战术板看懂一次配合，再选一名进攻球员，用第一人称练习跑位、传球和投篮。中锋提中、后卫发起、射手战术各有三种 2–3 联防反应。「即时演练」随机抽取其中一题，让你根据场上防守决定如何处理球。结束后可以在「即时回放」看本轮实际跑位和球路。

## Quest 3 试玩版

两个应用可以同时装在同一台 Quest 3 上，各自保存练习记录。安装后在头显的「应用库 → 未知来源」里按名称打开，拔掉 USB 线即可玩。[Quest 发布页](https://github.com/Farewellxxxx/AIAA-4435-CourtX-Project/releases/tag/quest-v0.7.4) · [两版一起下载（ZIP）](https://github.com/Farewellxxxx/AIAA-4435-CourtX-Project/releases/download/quest-v0.7.4/CourtX-Quest-Compare.zip)

| 应用 | 球场上的地图和提示 | 单独下载 |
| --- | --- | --- |
| CourtX Quest · 经典版 0.7.2 | 小地图与文字常显 | [经典版 APK](https://github.com/Farewellxxxx/AIAA-4435-CourtX-Project/releases/download/quest-v0.7.4/CourtX-Quest-0.7.2.apk) |
| CourtX Quest Grip · 握键版 0.7.4 | 右手中指按住侧面的握键，在正中查看地图与文字，松手收起 | [握键版 APK](https://github.com/Farewellxxxx/AIAA-4435-CourtX-Project/releases/download/quest-v0.7.4/CourtX-Quest-Grip-0.7.4.apk) |

## Windows、macOS 和 Android 手机版 v0.7.0

Windows 和 Mac 下载 ZIP 并完整解压，Android 设备下载 APK。三个版本都可以离线玩。[GitHub 发布页](https://github.com/Farewellxxxx/AIAA-4435-CourtX-Project/releases/tag/v0.7.0)

| 系统 | 下载 | 启动方式 |
| --- | --- | --- |
| Windows x64 | [Windows 试玩包](https://github.com/Farewellxxxx/AIAA-4435-CourtX-Project/releases/download/v0.7.0/CourtX-Windows-x64.zip) | 双击 `Start-CourtX.cmd` |
| macOS · M 系列或 Intel | [Mac 通用试玩包](https://github.com/Farewellxxxx/AIAA-4435-CourtX-Project/releases/download/v0.7.0/CourtX-macOS-Universal.zip) | 双击 `CourtX.app` |
| Android · 64 位 ARM 手机或平板 | [Android 安装包](https://github.com/Farewellxxxx/AIAA-4435-CourtX-Project/releases/download/v0.7.0/CourtX-Android-arm64.apk) | 在设备上打开 APK 安装，然后横屏启动 CourtX |

第一次玩可以在「战术板」选择「中锋提中」，看一遍示范，再点右下角以推荐角色开始。电脑上用 WASD 移动，鼠标转头，瞄准队友或篮筐后按 Q 传球或投篮。Android 上用左下摇杆移动，滑动场地转头，瞄准后点右下角的出球按钮。[首次打开与完整操作](docs/FIVE_PLAYER_GUIDE_ZH.md)

## 从 Windows 仓库副本启动

拿到仓库后，双击根目录的 **`Start-CourtX.cmd`**。仓库包含完整的 Windows x64 程序，下载完成即可离线玩，无需安装 Unity。

```powershell
git clone --branch main https://github.com/Farewellxxxx/AIAA-4435-CourtX-Project.git
cd AIAA-4435-CourtX-Project
.\Start-CourtX.cmd
```

已有 `main` 工作副本时，在仓库根目录运行 `git pull --ff-only`，再启动。也可以在 GitHub 的 `main` 页面选择 **Code → Download ZIP**，完整解压到可写目录后双击启动。实际程序在 `Player/win-x64/CourtX.exe`，练习记录保存在旁边的 `Replays5v5`。

## 用 Unity 开发

Windows 上双击 **`Tools/Open-Unity.cmd`**。它会查找项目指定的 Unity 中国版 `2022.3.62f3c1`，打开 `FivePlayerTraining.unity`。首次使用会引导安装，安装完成后再双击。编辑器中按 ▶ 试玩，选 **CourtX → Build Windows Player** 构建到 `Unity/Builds/Windows/CourtX.exe`。[安装、命令行构建和规则检查](docs/FIVE_PLAYER_GUIDE_ZH.md#用-unity-开发)

macOS 上在 Unity Hub 中添加仓库内的 `Unity` 文件夹，使用同版本编辑器打开工程，双击 `Assets/CourtX/Scenes/FivePlayerTraining.unity` 并按 ▶。要导出通用 Mac 应用，在 **File → Build Settings** 中选择 **macOS** 和 **Intel 64-bit + Apple silicon**，点击 **Build**。

## 历史版本

<details>
<summary>展开此前各版的本机程序路径、操作和接入说明</summary>

11 月 21 日五人制版本发布在当时的本机目录 `Windows_FivePlayer_1121_Zone/CourtX.exe`。中锋提中、后卫发起、射手战术各有三种防守反应。战术板和第一人称练习按同一组 CourtLab 站位、掩护和持球顺序推进。3D 中移动鼠标转动视角，准星下方显示球权，对准队友或篮筐按 Q 传球或投篮。进球后自动保存并打开实际回放。详见[五人制使用说明](docs/FIVE_PLAYER_GUIDE_ZH.md)。

上个版本保存在 `Windows_FivePlayer_1120_Finish/CourtX.exe`。

11 月 18 日逐拍练习版入口为 Windows_FivePlayer_1118_Guided/CourtX.exe。

11 月 17 日教学时长更新版使用 `Windows_FivePlayer_1117_Timing/CourtX.exe`，分享包为 `CourtX_FivePlayer_20261117_Timing.zip`。2D 教学演练在传球结果确定后收尾，右侧显示配合达成、中断或未形成机会。实际练习仍按原录制时长播放。参见[最新说明](docs/FIVE_PLAYER_GUIDE_ZH.md)。

11 月 14 日五人制入口：`Windows_FivePlayer/CourtX.exe`。战术板与即时回放共用可拖动的 2D 核心；支持三套进攻预设、整体 2–3 联防反应、悬停任务和短时渐隐轨迹。正常 3D 为 5v5，Q 按一下直接传球，E 要球，C 重新 call，V 结束并回放。没有读防守挑战，也不把 2D What-if 带入 3D。参见[五人制使用说明](docs/FIVE_PLAYER_GUIDE_ZH.md)。源码分支 `feature/five-player-workbench`，场景 `FivePlayerTraining.unity`，构建入口 `FivePlayerAuthoring.Build`。分享时复制整个程序文件夹，或解压 `CourtX_FivePlayer_20261114.zip`。

以下为保留的旧版说明；旧版程序和 3v3 回放仍可独立使用。

2D 轨迹优化版入口：`Windows_Readability/CourtX Learning.exe`。球员轨迹提高对比度、增加方向提示，点击圆标可聚焦单人；金色空中球路与白色虚线出手目标分开，时间轴标出传球时刻。旧程序保留。详见[轨迹阅读说明](docs/REPLAY_READABILITY.md)。本地分支 `feature/replay-readability`，构建入口 `LearningAuthoring.BuildReadability`。

界面修整版入口：`Windows_LearningPolish/CourtX Learning.exe`。本轮针对文字清晰度、字号与换行、球场曲线、球员外圈和页面控件；沿用原有配合与交互逻辑。旧的 `Windows_Learning` 完整保留。详见[修整与验证记录](docs/LEARNING_POLISH.md)。源码分支 `feature/learning-visual-polish`，保留版标签 `v0.5-learning-stable-20261111`；新程序使用 `LearningAuthoring.BuildPolish` 单独构建。

当前学习中心入口：本机 `Windows_Learning/CourtX Learning.exe`。同一程序提供战术演练、真实 A/B 对比、六道读防守挑战、第一人称练习和历史回合复盘。按 V 结束练习并保存；复盘页点击“同一开局再练”。完整文件夹一起复制即可运行。

学习中心开发分支为 `feature/tactical-learning-hub`，升级前稳定版标签为 `v0.4-recap-stable-20261111`。使用 Unity 的 `LearningAuthoring.Build` 构建新版本；旧程序目录均保留。参见[中文使用说明](docs/LEARNING_GUIDE_ZH.md)、[383 项检查和三轮试玩](docs/LEARNING_RESULTS.md)、[接口说明](docs/LEARNING_INTEGRATION.md)。以下保留既有版本说明。

战术版入口：本机 `Windows_Tactics/CourtX Tactics.exe`。打开后选择“高位挡拆”或“高位接应 · 传切”，再选择 01 持球开局或 04 无球开局。Unity 场景为 `Assets/CourtX/Scenes/TacticalTraining.unity`。旧的自由练习仍在 `Windows/CourtX.exe` 和 `HalfCourt.unity`。

源码稳定版在 `main`，标签 `v0.1-free-practice`；战术开发在 `feature/tactical-training`。Git 仓库不提交 Unity 缓存、Windows 构建和原始录像。下载源码后用 Unity 2022.3.62f3c1 打开 `Unity` 文件夹；通过 `TacticalAuthoring.Build` 可输出独立 Windows 战术版。

| 战术版操作 | 输入 |
| --- | --- |
| 走 / 跑 | WASD；按住 Shift 加速 |
| 实时俯视 | 按住 Tab；移动与 NPC 更新继续进行，松开回第一人称 |
| 选传球目标 | 1 / 2，在另外两名进攻队友间选择；HUD 显示球衣号码 |
| 传球 | 持球时按住 Q 收球，松开传给所选队友；蓄力增加球速 |
| 要球 | 无球时 E；AI 判断距离和防守线，不能传时显示原因 |
| 重开当前组合 | R |
| 选战术 / 角色、暂停 | Esc 打开菜单；Esc 或“继续当前回合”恢复 |
| 收起帮助 | F1 |

你一直操控选定的角色，球权变化不会自动切换人物。无球时 E 是请求传球，不会把篮球直接召回。地面绿圈是当前建议位置；允许自行跑位。橙色准星提示传球线路有风险，绿色表示当前判断有空当，但移动中的防守人仍可能截断。

高位挡拆：04 到圈内站定 → 01 从右侧绕过掩护 → 04 顺下接球。高位接应：04 提到罚球线附近接球 → 01 从外侧切入 → 04 回传。两套都是局部 3v3 配合，不是完整五人 2–3 联防。本版以完成一次配合为目标，未加入投篮计分、篮板或完整比赛规则。

详细接口见 [战术接入说明](docs/tactical-integration.md)，研究与许可证记录见 [参考来源](docs/tactical-sources.md)，试玩证据见 [验证记录](docs/tactical-results.md)。

11 月 8 日传接球改进：[三轮迭代记录](docs/pass-receive-refinement.md)。传球现在带有跑动提前量；球出手后，接球光圈固定，临时反向跑可能接不到。防守人背身碰球会弹开，正面看见来球才可能接稳。无球 E 请求保留 3.5 秒，菜单暂停不消耗时间，球权变化或超时会取消。此前战术版保存在 `v0.2-tactics-before-refinement` 标签。

## 稳定自由练习版（保留）

双击同目录 `Windows/CourtX.exe` 进入半场。分发时一起复制整个 Windows 文件夹。这个版本用桌面第一人称视角检查站位、遮挡和距离。

| 操作 | 输入 |
| --- | --- |
| 前后左右移动 | WASD 或方向键 |
| 跑步 | 按住左或右 Shift，松开恢复走路 |
| 转头 | 单击画面后移动鼠标，或按住右键拖动 |
| 实时俯视 | 按住 Tab 查看，松开立即回第一人称，期间可以继续移动和跑步 |
| 蓄力抛球 | 按住 Q 收球蓄力，松开沿视线方向抛出，最长蓄力 1.2 秒 |
| 收回篮球 | E。抛出 6 秒后也会自动回到手边 |
| 回到持球人起点并收球 | R |
| 隐藏 / 显示操作提示 | F1 |
| 释放鼠标 | Esc |

在 Unity Hub 添加 `Unity` 文件夹，使用 2022.3.62f3c1 打开。双击 `Assets/CourtX/Scenes/HalfCourt.unity`，按 Play。项目使用 Built-in Render Pipeline。

## 场景与角色交接

球场宽 15 m、纵深 14 m，另设缓冲区。底线中点为世界原点，Y 轴朝上，从弧顶攻筐沿 +Z。1 单位对应 1 m。场地、场线、篮架和碰撞保存在 `Assets/CourtX/Prefabs/HalfCourt.prefab`。

场景里的 `Scenario - High screen right corner` 持有 `CourtLayout`。六个出生点位于其 `SpawnPoints` 子物体中。移动或旋转这些空物体可以编辑开局站位。根节点在脚底，蓝色 Z 轴指向角色面朝的方向。

| CourtRole | 预览站位 |
| --- | --- |
| BallHandler | 弧顶持球人，第一人称视角。俯视图用 YOU 和朝向箭头标出 |
| Screener | 左侧掩护队友，青色 04 |
| CornerShooter | 右侧底角队友，青色 05 |
| OnBallDefender | 持球人对位，橙色 11 |
| ScreenDefender | 掩护人对位，橙色 12 |
| HelpDefender | 弱侧协防人，橙色 13 |

正式接入时，禁用 `PreviewOnly - disable for team integration` 整个根节点，启用团队自己的摄像机、音频监听器和人物。球场和站位会保留。给角色的生成脚本拖入场景内的 `CourtLayout` 引用，再用角色枚举读取出生点。

```csharp
using CourtX;
// layout 为场景中的 CourtLayout；actorRoot 的原点在角色脚底。
layout.PlaceAtSpawn(actorRoot, CourtRole.Screener);
Transform playerStart = layout.GetSpawn(CourtRole.BallHandler);
// XR 接入时，以 playerStart 的位姿放置 VR Rig 的地面根节点。
```

`ScreenPoint`、`RollTarget`、`WeakSideCorner` 是可拖动的地面战术点，`RimTarget` 是篮筐中心。另一套战术可以复用同一个球场，另存场景并调整起点和战术点。

当前五名占位人保持静止。走路速度为 3 m/s，按住 Shift 时为 5.5 m/s，可在 Walkthrough 的 Inspector 中调整。预览篮球在右手侧自动运球，Q 收球和松手使用 Rigidbody 抛球，球会与球场碰撞。正式人物动画、队友接球、NPC 决策与头显输入由团队后续接入。

篮球和手臂也在 `PreviewOnly` 下。后续可以调用 `PreviewBasketball.BeginCharge()`、`Release()`、`Recall()`，并读取 `IsCharging`、`IsAirborne`、`Charge01`。关闭整组预览对象后即可接入团队正式角色。

首轮验场时可以先从弧顶横移两步，转头看右侧底角，再按 Tab 核对两名弱侧球员的相对位置。俯视图使用场上对象当前的位置，青色圆标为进攻方，橙色方标为防守方，号码和球衣一致。

最新录像为 `Preview/Playtests/controls-20261106.mp4`，包含走路、Shift 跑步、移动中按住/松开 Tab、右手运球和 Q 蓄力抛球。录像由 Unity Play 模式的同一套控制函数逐帧驱动，直接采集场景相机。独立程序还会显示可按 F1 收起的键位提示。此前的 `final.mp4` 是 11 月 2 日版本。

</details>
