# CourtX Quest 3 同学接手说明 · 0.7.11

在[项目首页](../README.md#下载与安装)选「Quest 3 安装包」或「Quest 开发交接包」。单独下载的文件叫 `CourtX-Quest-0.7.11.apk`，交接包里的同一份文件叫 `CourtX-Quest.apk`。请按手头的文件名操作。

## 拿到这台头显就想玩

戴上头显，在应用库里的「未知来源」打开 **CourtX Quest**。这台借给大家的机器已经装好，试玩时可以拔掉数据线。在常显模式里，场上按右手 B，选「调整场上布局」，用右手指针对准一个框，食指按住 RT 拖动，松开放下。选择完成可保存，也可以恢复默认。握键模式里，按住右手中指的握键看提示。

## 拿到一个 APK，想装到这台头显

Windows 和 Mac 都可以通过 USB 安装。把交接包解压，用能传数据的 USB 线连到头显。新电脑第一次连接时，戴上头显确认「允许 USB 调试」。本机需要 Android SDK Platform-Tools 里的 adb。Windows 如识别不到设备，按 Meta 指引安装 Quest ADB 驱动。已开启开发者模式的这台头显可直接使用上述流程，无需在同学的电脑上安装 Unity 或 Meta Horizon Link。

在 Codex 中打开解压出来的文件夹，复制下面这句话即可。

> 请帮我把这个文件夹里的 CourtX-Quest.apk 装到我用 USB 连接的 Quest 3 上。先检查 adb devices -l 显示 device，核对包名和已有版本，保留回放和设定，使用 adb install -r。遇到签名冲突、较新版本或多台设备时先告诉我，不要卸载、清数据或强制降级。

[Android 的 Platform-Tools 下载](https://developer.android.com/tools/releases/platform-tools) · [Meta 的设备连接和驱动说明](https://developers.meta.com/vr/documentation/unity/unity-software-setup/)

自行安装时，先让 `adb` 在终端中可用，在 APK 所在目录运行 `adb devices -l`。看到自己的 Quest 3 状态为 `device` 后，单独下载的安装包使用 `adb install -r CourtX-Quest-0.7.11.apk`，交接包里的安装包使用 `adb install -r CourtX-Quest.apk`。出现 `Success` 后即可在头显中打开应用。

## 想让 Codex 改游戏

在 Windows 或 Mac 上解压**整个交接包**，用 Codex 的本地模式打开包含本文的文件夹。Unity/Assets/CourtX 是游戏源码，旁边的 ThirdPartyNotices 也要保留。只读、编辑源码和整理改动可以先做，不用先接头显或安装 Unity。头显里安装的 APK 是编译成品。

可以直接告诉 Codex：

> 请读这个文件夹的接手说明。我想把〔想改的东西〕改成〔期望的效果〕。先找到对应实现。改好后请用 CourtXClassroomBuild.Build 生成并排安装的测试版，只安装 CourtX Classroom，保留原来的 CourtX Quest 和练习回放。

要在自己的电脑上从源码生成 APK，安装 Unity Hub、项目指定的 Unity 2022.3.62f3c1 和 Android Build Support，勾选 Android SDK & NDK Tools、OpenJDK。首次启动可能需要自己登录并激活 Unity、联网解析依赖。确认 Android SDK 装有 API 34。本项目已设好 Quest 编译开关和 XR 包版本。

1. 在 Unity Hub 里添加解压后的 Unity 子文件夹。首次打开等资源导入完成。
2. 打开 File → Build Settings，选 Android 并点 Switch Platform，等脚本重新编译。
3. 点 CourtX → Build Quest Classroom APK。完成后，交接包根目录的 Builds 文件夹里会出现 CourtX-Classroom.apk。Codex 也可用同一个入口从命令行构建。
4. 用上面的 USB 方法安装这份测试 APK。在头显里打开 **CourtX Classroom**。测试版使用独立的应用名、包名和存储空间。正式版的回放可继续在 **CourtX Quest** 查看。多位同学如用各自的测试签名，建议让同一台电脑负责更新同一测试版。

暂时不装 Unity 的同学可以把改过的源码交回已有 Unity 环境的 Windows 电脑打包，再用自己的电脑装 APK。更新共享的正式版需由原签名的维护者打包。请保留项目原有正式版的签名管理方式。

[Unity 中国历史版本下载，选择 2022.3.62f3c1](https://unity.cn/tuanjie/releases) · [Unity Android 环境安装](https://docs.unity3d.com/2022.3/Documentation/Manual/android-sdksetup.html) · [Android 应用签名和更新](https://developer.android.com/studio/publish/app-signing)

## 给协助接手的 Codex

- 真机正式版包名为 `com.courtx.fiveplayer.quest`，随附 APK 的 SHA-256 为 `F054E76B06D693342439ADCA30B2D0AD48869AC9810E299A991654DD1D8C3B19`。
- 头显测试版包名为 `com.courtx.fiveplayer.quest.classroom`。本地打包使用编辑器参数 `-batchmode -quit -projectPath <Unity 工程绝对路径> -buildTarget Android -executeMethod CourtXClassroomBuild.Build -logFile <日志绝对路径>`。Windows 须等待编辑器进程结束。macOS 使用 Unity.app/Contents/MacOS/Unity。需要更新正式版时，由原维护者使用原签名和正式构建入口。
- Quest 输入和 HUD 在 `FiveQuestRig.cs`、`FiveQuestHud.cs` 和 `FiveQuestHud.Layout.cs` 中。战术逻辑可从 `FiveDrill.cs` 查起。构建入口会为 Quest 3 设置 OpenXR、Touch 手柄、Vulkan 和 ARM64。
