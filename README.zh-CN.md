# swf2exe_rebuild

[English](README.md) | **简体中文** | [繁體中文](README.zh-TW.md)

把 SWF 影片打包成可独立运行的 EXE。界面为自绘的现代 WinForms，支持拖拽、中文路径、多语言与系统深浅色主题；转换逻辑与旧版 `sWf2eXe.exe` 完全一致，输出逐字节相同。

本项目是 `sWf2eXe.exe` 的重写版。原程序为 **Trong SWF to EXE Converter**（作者署名 Trong® Corporation，网站 `wWw.Trong.Tk` 已无法访问），原始文件信息：`sWf2eXe.exe`，文件说明 `SWF to EXE Converter`，界面语言越南语，版权 © Trong® Corporation。重写版保留原有的输出格式与工作方式，界面、代码与交互全部重写。

## 功能

- 拖拽 SWF 文件或文件夹到窗口任意位置，支持一次拖入多个。
- 添加文件使用系统 `IFileOpenDialog`，支持多选、最近目录、中文与长路径。
- 添加文件夹默认递归收集子文件夹，可取消勾选；文件夹里没有 SWF 时会给出提示。
- 列表每行三行信息：文件名、`源` 原始路径、`目标` 生成路径，右侧为大小、状态与单独的 × 移除按钮。支持多选、右键菜单、双击定位、Ctrl+A、Delete。修改输出目录后目标路径会立即刷新。
- 状态栏显示当前还有多少个待处理文件。
- 主要控件都有悬停提示：添加文件夹、清空、包含子文件夹、同名策略、播放器内核等。
- 同名输出默认自动编号（下拉第一项），也可改为每次询问、直接覆盖或跳过，并能“应用到全部”。
- 转换在后台线程执行，逐文件更新状态与总进度，可随时取消；写入使用临时文件，失败不会留下半个 EXE。
- 界面语言：简体中文、繁體中文、English；主题按钮显示点击后切换到的外观（如当前浅色时显示「深色模式」），也可按 Ctrl+T，选择会立即保存，下次启动保持。
- 布局自上而下：标题与内核、语言、主题、关于 → 文件操作与包含子文件夹、同名策略 → 输入列表（可为空）→ 待处理数量与进度 → 输出目录与转换按钮同一行。
- 「关于」页面分六类介绍：概览、输出格式、内核区别（11.4 与 32.0 的差异与选择建议）、文件位置、快捷键、关于本项目（来源与原作者）。
- 设置保存在 `%LOCALAPPDATA%\SwfToExe\settings.ini`（语言、主题、输出目录、内核、递归、同名策略、最近目录）。
- 命令行模式可批量转换，便于脚本调用。

## 构建

需要 Windows 10/11 与 .NET Framework 4.8（系统自带），不需要 .NET SDK：

```bat
swf2exe_rebuild\build.cmd
```

脚本调用 `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`，生成 `swf2exe_rebuild.exe`（约 120 KB），内核位于 `kernels\`。

## 测试

```bat
swf2exe_rebuild\run-tests.cmd
```

覆盖 FWS/CWS 字节一致、中文与空格路径、非法 SWF、长路径（>260）、去重、自动编号、设置与工程往返、内核识别，共 11 项。

界面与转换流程的端到端测试（需要交互桌面，会真实转换、切换语言并截图）：

```bat
%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /codepage:65001 /target:exe ^
  /out:swf2exe_rebuild\bin\flow.exe /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
  swf2exe_rebuild\src\MainForm.cs swf2exe_rebuild\src\Theme.cs swf2exe_rebuild\src\Localization.cs swf2exe_rebuild\src\Ui\*.cs ^
  swf2exe_rebuild\src\Core\*.cs swf2exe_rebuild\src\Native\*.cs swf2exe_rebuild\tests\UiFlow.cs
swf2exe_rebuild\bin\flow.exe
```

## 命令行

```
swf2exe_rebuild.exe                        打开图形界面
swf2exe_rebuild.exe [选项] <文件或文件夹>...
  --out <目录>     输出目录，默认 <程序目录>\Output
  --stub <exe>     播放器内核，默认 kernels\flash-32.0-sa.exe
  --recursive      递归处理文件夹
  -h, --help       显示帮助
```

命令行下同名输出自动编号，不会覆盖已有文件。

## 输出格式

生成物 = 播放器内核 EXE + SWF 原始字节 + 8 字节尾标：

```
[stub EXE][SWF bytes][uint32 0xFA123456][uint32 SWF 长度]
```

播放器启动时读取文件末尾 8 字节，校验标记后定位并播放 SWF。旧版工具即采用这一格式，本项目不改写 SWF、不修改播放器，因此输出与旧版逐字节一致（`FileEG.swf` 的产物 SHA-256 为 `9460DDE3…BACCB00`）。

内核默认 `kernels\flash-32.0-sa.exe`（Flash Player 32），也可选 `kernels\flash-11.4-sa.exe`（Flash Player 11.4）或任意带相同尾标逻辑的播放器。内核决定能播放哪些 SWF；ZWS（LZMA 压缩）可原样打包，但需要支持它的内核。11.4 生成文件约 8.9 MB，对老游戏和旧 AS3 内容兼容性最好；32.0 生成文件约 15.5 MB，对新的 AS3 API、视频编码和安全修复支持更好。

## 目录

```
swf2exe_rebuild\
  build.cmd, run-tests.cmd
  kernels\              Flash Player 11.4 与 32.0 独立播放器（重命名）
  scripts\pack.ps1      生成 dist\swf2exe_rebuild-<版本>-win64.zip
  src\Program.cs        入口、命令行、崩溃日志
  src\MainForm.cs       主窗口与转换流程
  src\Theme.cs          配色、DPI、字体
  src\Localization.cs   三语文案
  src\Ui\               按钮、下拉框、列表、对话框等自绘控件
  src\Core\             转换、SWF 校验、内核探测、设置、工程、拖拽收集
  src\Native\           IFileOpenDialog、Win32 调用
  src\assets\           manifest 与图标
  tests\                Core 测试与界面流程测试
  docs\                 界面截图
```

## 发行

```powershell
pwsh swf2exe_rebuild\scripts\pack.ps1
```

脚本先运行 `build.cmd`，再把 `swf2exe_rebuild.exe`、`kernels\`、各语言 README、`THIRD-PARTY.md` 放入临时目录，生成：

```
dist\swf2exe_rebuild-1.0.0-win64.zip
```

压缩包解压即可运行，不需要安装程序。内核随包分发；如需单独更新内核，替换 `kernels\` 下的同名文件即可。

## 版本管理

仓库包含全部源码、测试、文档与两个播放器内核（约 24 MB），`bin\` 与 `dist\` 不纳入。内核重命名为 `flash-11.4-sa.exe`、`flash-32.0-sa.exe`，便于在仓库和发行包中识别来源与版本；旧目录 `Lib\SA.exe`、`Lib\flashplayer_sa.exe` 仍会被程序识别，用于兼容旧安装。

## 界面

![浅色](docs/screenshot-light-zh.png)

![深色](docs/screenshot-dark-zh.png)

列表里每个文件分三行显示名称、源路径与目标路径，行尾的 × 可单独移除：

![列表](docs/screenshot-list-zh.png)

「关于」页面（左侧分类，右侧滚动内容）：

![关于](docs/screenshot-about-zh.png)

## 来源

- 原程序：Trong SWF to EXE Converter（`sWf2eXe.exe`），作者署名 Trong® Corporation，网站 `wWw.Trong.Tk`。
- 版权：© Trong® Corporation. All rights reserved.
- 重写版仅复用公开的输出格式与工作方式，不包含原程序的代码；原始程序的版权归其作者所有。
