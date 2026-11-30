# 中文连点器 (Speed AutoClicker CN)

**English** — A lightweight Windows auto-clicker with a fully Chinese UI, written in C# / WinForms and compiled with the .NET Framework 4.8 compiler that ships with Windows (no SDK, no runtime to install).

- 1–1000 clicks per second, left/middle/right button, fixed point or follow cursor
- Image targeting: template matching with live tracking, so moving targets still get clicked
- Macro recording / playback (saved as `.macro` files)
- Elevation-aware: detects UIPI-protected target windows and tells you instead of silently failing
- Dark and light themes, global hotkeys, tray support, config auto-save

**Grab the ready-to-run exe from [Releases](https://github.com/444359/speed-autoclicker-cn/releases)**, or build it yourself with `build.bat`.

---

一个用 C# / WinForms 手写的 Windows 连点器，**纯中文界面**，单文件 exe，不依赖 .NET SDK、不需要安装任何运行库（用系统自带的 .NET Framework 4.8 编译）。

**直接下载可执行文件：[Releases](https://github.com/444359/speed-autoclicker-cn/releases)**

![深色界面](docs/dark.png)

## 功能

| 模块 | 说明 |
|---|---|
| 连点 | 1–1000 次/秒，左/中/右键，跟随鼠标或固定坐标 |
| 触发 | 全局热键（默认 F6 开始 / F7 停止 / F8 取坐标），热键可改 |
| 高级 | 按下时长、随机抖动（±%）、后台点击（PostMessage，不移动鼠标） |
| 停止条件 | 点满 N 次 / 运行 N 秒后自动停止 |
| 图像瞄准 | 截一块目标图，自动在屏幕上找到它并点击；命中后小范围跟踪，找不到就一直等 |
| 宏录制 | 录制鼠标点击序列与间隔，可循环回放，支持保存/加载 `.macro` 文件 |
| 安全 | 目标点在本窗口内会拒绝启动；目标窗口是提权进程会提前提示 |
| 其他 | 深浅两套主题、托盘常驻、配置自动保存、单实例 |

![浅色界面](docs/light.png)

## 系统要求

- Windows 10 / 11（.NET Framework 4.8 为系统自带）
- 编译不需要 Visual Studio，也不需要 .NET SDK

## 编译

双击 `build.bat`，或用命令行：

```bat
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /platform:anycpu /optimize+ /codepage:65001 /out:build\中文连点器.exe /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll src\*.cs
```

产物在 `build\中文连点器.exe`。

> 源码按模块拆分：`Native.cs` 平台调用、`Settings.cs` 配置、`Engine.cs` 点击引擎、`AimFinder.cs` 模板匹配、`Macro.cs` 录制回放、`UiKit.cs` 自绘控件、`Theme.cs` 配色、`MainForm.cs` 界面。

## 使用

1. 运行 `中文连点器.exe`
2. 设定频率、按键、点击位置
3. `F6` 开始、`F7` 停止

固定坐标：把鼠标移到目标位置按 `F8`，坐标会自动填入并切到「固定坐标」。

图像瞄准：

1. 用 `Win+Shift+S` 截一小块要点的东西，存成 png
2. 在「瞄准」页点「选择图片…」载入，可点「测试查找」验证（会画个蓝框）
3. 回「连点」页把点击位置选成「图像瞄准」，`F6` 开始

配置文件在 `%APPDATA%\中文连点器\settings.txt`，删除即恢复默认。

## 已知限制

- **提权窗口**：Windows 的 UIPI 会拦住低权限进程发往高权限窗口的输入。要点击任务管理器、以管理员启动的程序等，本程序也必须以管理员身份运行（设置页有「以管理员身份重启」按钮）。
- **受保护进程（PPL/PP）与 SYSTEM 级窗口**：任何用户态程序都无法点击，程序会在启动前检测并提示。
- **内核反作弊游戏**：合成输入带有可识别特征（`LLMHF_INJECTED` 等），带内核反作弊的网游能识别；这类场景请勿使用。
- **图像识别**是灰度模板匹配，目标缩放/旋转/半透明变化时会失效；4K 全屏搜索一次约 100–250ms。
- 后台点击（PostMessage）不是所有程序都接受，浏览器一般可以，游戏多半不行。

## 免责声明

本项目仅供学习 Windows 输入模拟与界面开发，以及用于你自己拥有或获授权环境中的重复性操作。请遵守目标软件/游戏的服务条款；由使用方式引起的账号或其它后果由使用者自负。

## 许可

MIT，见 [LICENSE](LICENSE)。
