# DynamicIsland

Windows 11 桌面灵动岛：按 `Ctrl+Alt+D` 把前台窗口收进屏幕顶部中央的深黑毛玻璃胶囊（窗口只是最小化，任务栏按钮保留），从面板一键恢复。

## 环境

- Windows 11 x64
- .NET 10 SDK（用户级安装：`%LOCALAPPDATA%\Microsoft\dotnet`）

## 运行

### 方式一：双击 `run.bat`（推荐）

在文件资源管理器中双击项目根目录的 [run.bat](run.bat)，或打开命令提示符执行：

```bat
D:\DynamicIsland\run.bat
```

该脚本会自动定位 SDK、设置环境变量并切到项目目录，从任何位置运行都可以。

### 方式二：手动命令

先把命令行切到项目目录（必须，否则会报“路径不存在”）：

```powershell
cd D:\DynamicIsland
```

再执行：

```powershell
$env:DOTNET_ROOT = "$env:LOCALAPPDATA\Microsoft\dotnet"
$env:NUGET_PACKAGES = "D:\DynamicIsland\.packages"
& "$env:LOCALAPPDATA\Microsoft\dotnet\dotnet.exe" run --project src\DynamicIsland.App
```

## 使用

- `Ctrl+Alt+D`：收纳最前台窗口（最小化并加入岛）
- 单击胶囊：展开/收起面板
- 单击条目图标：恢复并聚焦该窗口
- 右键条目：恢复 / 移出收纳 / 关闭窗口（关闭前二次确认）
- 全部恢复：一键恢复并清空列表
- 拖动胶囊：改变位置，位置自动记忆
- 无内容时自动淡出；鼠标移到屏幕顶部中央唤出
- 托盘菜单：显示/隐藏岛、自动隐藏开关、退出

收纳列表仅在本次会话有效；重启后列表清空，但窗口仍最小化保留在任务栏。

## 测试

```powershell
& "$env:LOCALAPPDATA\Microsoft\dotnet\dotnet.exe" test
```

## 结构

- `src/DynamicIsland.Core` — 纯逻辑（收纳模型、排除规则、几何、设置），依赖 `IWindowController` 接缝
- `src/DynamicIsland.App` — WPF 界面与 Win32 实现
- `tests/DynamicIsland.Core.Tests` — xUnit 单元测试（假窗口控制器）
- `.scratch/dynamic-island/spec.md` — 需求规格
