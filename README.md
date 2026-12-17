# AVProZoom

作者：limit-x（GitHub：https://github.com/limit-x/AVProZoom）​‌‌​‌‌​​​‌‌​‌​​‌​‌‌​‌‌​‌​‌‌​‌​​‌​‌‌‌​‌​​​​‌​‌‌​‌​‌‌‌‌​​​

为《你好！我们还有场恋爱没谈》（Steam AppID 3167180）做的“鼠标滚轮缩放 / 放大后左键拖拽平移 / 右键复位”Mod。

> **本项目不是通用 Mod**：它是针对这一款游戏（Unity 2021.3 Mono + AVProVideo 的 `DisplayUGUI` 显示链路，以及该作 `PlayForm` / `PlayVideoForm` 的点击呼出控制条逻辑）专门适配并验证的。不同影游的引擎、播放器、UI 层级和输入实现各不相同，**本插件不对其他游戏做可用性承诺**；即使同为 Unity Mono + AVProVideo，也可能需要逐游戏调整或重写（例如《你好！我们还有场恋爱没谈-番外篇》是 Unity 2022 IL2CPP + HybridCLR，已单独建立项目 [`AVProZoom-IL2CPP`](https://github.com/limit-x/AVProZoom-IL2CPP)）。

- 不改游戏原文件、不动视频文件、不改游戏脚本；只给视频显示组件 `DisplayUGUI` 换一个采样窗口 `uvRect`。
- 缩放只作用于视频画面本身，UI、按钮、聊天、字幕不受影响。
- 纯托管插件（MSIL），不依赖 CPU 厂商、显卡或原生解码器。

## 功能

- 播放视频时，鼠标滚轮放大 / 缩小（默认每格 1.15 倍，范围 1x–4x，以鼠标位置为锚点）。
- 放大后按住鼠标左键拖动，平移画面（拖到边缘自动停住）。
- **放大状态下左键不会触发原版“呼出进度控制条 / 画面变暗”**（原版左键功能未改动：未放大时照常点击呼出；放大时仍可按原版 Space 呼出控制条，或先右键复位）。
- 鼠标右键恢复 1x。
- 自动适配视频的 `ScaleToFit`、`ScaleAndCrop`、`StretchToFill` 三种显示模式。
- 切换视频时自动复位 1x（可配置关闭）。
- 全程写日志，绑定失败或异常时只禁用自己，不影响游戏运行。

## 已验证环境

| 平台 / 硬件 | 状态 |
|---|---|
| Windows 11 x64，Intel CPU（Core Ultra 5 225H / Arc 130T 核显） | 已实机验证：《你好！我们还有场恋爱没谈》Steam 版 v1.1.0，Unity 2021.3.22f1 Mono，AVProVideo 3.2.0 |
| Windows x64，AMD CPU | 预期可用：插件是纯托管 IL，无任何 cpu vendor / 指令集 / 显卡判断；BepInEx 的 Windows 加载器是通用 x64。开发机没有 AMD 平台，未实机测试 |
| macOS（Intel / Apple Silicon） | 插件 DLL 是同一份跨平台托管代码；仓库附带 BepInEx 5.4.23.6 `macos_universal`（`libdoorstop.dylib` 含 x86_64 / arm64 / arm64e）和 `scripts/install_mac.sh`。开发机只有 Windows，**macOS 路径未实机验证** |
| 其他 Unity Mono + AVProVideo 游戏 | **不保证适用（本项目非通用）**：按本作适配，未对其他游戏验证。即使同为 AVProVideo，DisplayUGUI 所在 Canvas / 遮罩、点击层实现、输入占用、播放器版本都可能不同，需自行验证或单独适配，不要直接套用 |
| 《你好！我们还有场恋爱没谈-番外篇》 | 请使用单独项目 [`AVProZoom-IL2CPP`](https://github.com/limit-x/AVProZoom-IL2CPP)（Unity 2022 IL2CPP + HybridCLR，BepInEx 6）；本插件不适用 |
| 其他 Unity IL2CPP 游戏（如 Five Hearts 2 等） | 不支持：需要 BepInEx 6 IL2CPP / Il2CppInterop 单独适配 |
| 不是 AVProVideo 的游戏（Unity VideoPlayer、Electron 等） | 不支持 |

游戏更新如果改了 `DisplayUGUI` 的接口，日志会记录 `Bind failed` 并自动禁用缩放，不会让游戏崩溃。

## 安装（Windows）

1. 完全退出游戏（包括 Steam 里的进程）。
2. 双击项目根目录的 **`install.bat`**。

脚本会自动在 Steam 库（注册表 + `libraryfolders.vdf`）以及 Epic Games（Epic Games Launcher 清单：`%ProgramData%\Epic\EpicGamesLauncher\Data\Manifests`、`%LOCALAPPDATA%\EpicGamesLauncher\Saved\Manifests`、`%LOCALAPPDATA%\com.epicgames.eglv2\import-scan\v1-items`，以及 `C:\Program Files\Epic Games` 默认安装目录）中查找名为 `你好！我们还有场恋爱没谈` 的游戏目录：

- 找到 1 个直接安装；找到多个时列出编号选择；
- 找不到时把游戏根目录（包含 `你好！我们还有场恋爱没谈.exe` 和 `*_Data` 文件夹）拖进窗口或粘贴路径后回车；
- 也可以直接传参：`install.bat "D:\Games\你好！我们还有场恋爱没谈"`。

安装会额外添加以下文件（**不会修改或覆盖任何游戏原始文件**）：

- `winhttp.dll`、`doorstop_config.ini`、`.doorstop_version`、`changelog.txt` —— BepInEx 5.4.23.6 Windows x64 加载器（取自 `third_party/BepInEx_win_x64_5.4.23.6.zip`，安装前校验 SHA256）；
- `BepInEx\core\...` —— BepInEx 核心；
- `BepInEx\plugins\AVProZoom\AVProZoom.dll` —— 本插件；
- 会把 `BepInEx\config\BepInEx.cfg` 的 `HideManagerGameObject` 设为 `true`。

> 为什么必须 `HideManagerGameObject = true`：本游戏启动后会卸载首个场景，默认设置下 BepInEx 的管理器对象会被一起清掉，日志里会看到插件刚加载就 `AVProZoom shutting down`，缩放不会生效。安装脚本会自动设置这一项。
>
> 安装脚本在复制前会校验 `dist\AVProZoom.dll` 是否包含作者水印（`limit-x` / `github.com/limit-x/AVProZoom` / `avprozoom-2026`），非官方构建会被拒绝。

### 卸载

双击 **`uninstall.bat`**（或 `install.bat -Uninstall`）：删除插件、插件配置；如果 BepInEx 是本 Mod 安装的且没有其他插件，会连同加载器一起删除。检测到其他 BepInEx 插件时只移除本插件并保留加载器。同样不会动任何游戏原始文件。

## 使用

1. 启动游戏，进入任意视频（开场 CG、主界面背景视频、剧情视频、视频回放均可）。
2. 鼠标滚轮放大 / 缩小（以鼠标位置为锚点）。
3. 放大后按住鼠标左键拖动可以平移画面。
4. 鼠标右键恢复 1x。
5. 视频切换时自动恢复 1x。

### 配置

首次启动游戏后会生成 `BepInEx\config\com.limit-x.avprozoom.cfg`（改完需重启游戏生效）：

```ini
[General]
Enabled = true

[Zoom]
Step = 1.15          # 每格滚轮倍率（1.01–2.0）
MaxZoom = 4          # 最大放大倍率（1.1–16）
RightClickReset = true
ResetOnMediaChange = true
LeftDragPan = true
SuppressClickWhenZoomed = true   # 放大状态下屏蔽游戏自身的左键点击（不呼出进度控制条）

[Log]
Verbose = true
```

## 日志

Mod 自己的日志按顺序尝试写入：

- Windows：`%LOCALAPPDATA%\AVProZoom\zoom.log`
- macOS：`~/Library/Logs/AVProZoom/zoom.log`
- 回退：Unity `persistentDataPath\AVProZoom\zoom.log` → 系统临时目录 `AVProZoom\zoom.log` → 插件目录 `logs\zoom.log`

重要日志同时镜像到 `BepInEx\LogOutput.log`。日志包括运行环境、发现的每个 `DisplayUGUI`（层级路径、`scaleMode`、`uvRect`、RectTransform、Canvas、父级遮罩）、每次缩放 / 拖拽 / 复位。反馈问题请附上 `zoom.log` 和 `LogOutput.log`。

## macOS 注意事项

仓库的 `third_party/BepInEx_macos_universal_5.4.23.6.zip` 是 BepInEx 官方 macOS 通用包，`AVProZoom.dll` 也是跨平台托管程序集。`scripts/install_mac.sh` 会：

- 找到/接受 `.app` 路径（默认搜索 `~/Library/Application Support/Steam/steamapps/common/你好！我们还有场恋爱没谈`）；
- 把 BepInEx 与插件放到 `.app` 所在目录，把 `run_bepinex.sh` 的 `executable_name` 设为该 `.app`；
- 写入 `HideManagerGameObject = true`（与 Windows 同理）；
- 打印通过 `./run_bepinex.sh` 或 Steam 启动选项启动的方法。

**未实机验证**，且 macOS 对已签名 Notarized 应用的 DYLD 注入有系统级限制，可能需要 `xattr -dr com.apple.quarantine`、ad-hoc 重新签名等操作；如果游戏本身是 Universal Binary，BepInEx universal dylib 已包含 arm64/arm64e，若游戏只有 x64 会走 Rosetta。遇到问题请附日志反馈。

## 从源码构建（Windows）

需要 .NET SDK（8.0 即可）和 Windows PowerShell 5.1：

1. 双击 **`build.bat`**（自动定位游戏目录并取 `*_Data\Managed` 下的 UnityEngine 程序集；解压 `third_party/BepInEx_win_x64_5.4.23.6.zip` 到 `.build/` 作为编译引用）；
2. 产物为 `dist\AVProZoom.dll`，脚本会校验水印并打印 SHA256；
3. `build.bat "D:\Games\你好！我们还有场恋爱没谈"` 可手动指定目录。

也可用 dotnet 直接构建：

```powershell
dotnet build src\AVProZoom.csproj -c Release -o dist `
  -p:BepInExDir=".build\bepinex\BepInEx\core" `
  -p:UnityManagedDir="D:\Games\你好！我们还有场恋爱没谈\你好！我们还有场恋爱没谈_Data\Managed"
```

## 工作原理

- 视频由 AVProVideo 的 `DisplayUGUI`（`MaskableGraphic` 子类）绘制。它用字段 `_uvRect`（公开属性 `uvRect`，setter 会调用 `SetVerticesDirty()`）决定采样哪一块视频纹理。
- 插件在每帧（0.25s 刷新一次）通过反射查找场景里活动的 `DisplayUGUI`，读取 `Player`、`ScaleMode`、`mainTexture`、`MediaPath`；收到滚轮/左键拖拽/右键时换算新的 `uvRect` 并写回。只改 UV 采样窗口，不改 RectTransform / Canvas / 遮罩，所以不会被父级 Mask 裁切，也不会影响 UI。
- 对 `ScaleAndCrop` 会复刻 `DisplayUGUI.GetDrawingDimensions` 的居中裁剪系数，对 `ScaleToFit` 会复刻等比适配后的实际画面区域，使鼠标锚点与拖拽 1:1 跟手。
- 纯反射访问 AVProVideo 类型，不硬引用 `AVProVideo.*.dll` 程序集，跨 AVProVideo 小版本、Windows/macOS 更稳；绑定不上时仅禁用自己。
- 放大状态下不呼出进度控制条：用 Harmony transpiler 扫描游戏程序集里调用 `UnityEngine.Input.GetMouseButtonDown` 的方法（本作命中 `PlayForm.Update`、`PlayVideoForm.Update`，不硬编码类名），在放大状态（`Zoom > 1`）时让这些调用返回 `false`；未放大时原样透传。UGUI EventSystem 与插件自身读取的是原始输入，所以放大/拖动时界面按钮照常可点，原版左键呼出控制条功能在未放大时完全不变。

## 许可与第三方

- 本插件源码与 `dist/AVProZoom.dll`：MIT，见 `LICENSE`。
- `third_party/BepInEx_win_x64_5.4.23.6.zip` / `third_party/BepInEx_macos_universal_5.4.23.6.zip` 为 BepInEx 5.4.23.6 官方发布包原样分发，许可证 LGPL-2.1，见 `third_party/BepInEx-LICENSE.txt`。
  - SHA256：Windows `6c57a714a892efb4e9e1fef63d608a3391f30ec984031c465404e4ee381a0755`
  - SHA256：macOS `2e711e21f6570da964fce4654b1976500dbe043f61778bce0008500078564638`
- 水印：`AVProZoom.dll` 内包含 `limit-x|github.com/limit-x/AVProZoom|avprozoom-2026`，日志头部与插件启动日志也会输出 `build=limit-x|...`。
