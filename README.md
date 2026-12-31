# 左屿 LeftDock

把鼠标移到主屏幕最左侧，桌面上的应用和文件就会展开。点一下打开，移开自动收起。平时没有悬浮按钮，桌面文件和快捷方式都留在原位。

[下载 Windows 版](https://github.com/pythonwalden/leftdock/releases/latest/download/LeftDock.exe) · [版本与校验值](https://github.com/pythonwalden/leftdock/releases/latest) · [作者主页](https://huangzhenyang.cn/#leftdock)

<img src="preview.png" alt="左屿的工具分类，显示常用工具、系统管理、开发与诊断三个分组" width="394">

*实际界面渲染，使用 Windows 系统工具作为示例数据。*

## 第一次使用

1. 将单文件 `LeftDock.exe` 放到固定目录，双击运行。适用于装有 .NET Framework 4.8 的 Windows 10 / 11。程序未签名。
2. 左屿运行时会隐藏资源管理器的桌面图标。鼠标贴住主屏左边缘约 0.15 秒即可展开。右键托盘图标可随时选择「显示原桌面图标」。
3. 从开发、智能、学习、日常、娱乐、工具、文件七类中选择，或在搜索框里输入名称、分类或分组。Enter 打开首项，Esc 清空搜索或收起。
4. 需要登录后自动运行时，在右上角菜单选择「开启登录自启」。要移除左屿，先关闭登录自启，再选「退出并恢复图标」，最后删除程序。

## 工作方式与限制

- 每次展开都读取当前用户和公共桌面的顶层条目，跳过隐藏项与系统项。按名称和扩展名分组，未知应用归入「工具 → 其他应用」。不递归扫描文件夹。
- 通过 Win32 隐藏桌面图标列表，不改文件位置。独立守护进程在主进程结束时尝试恢复原列表。若两个进程被同时强制结束，可在桌面右键菜单的「查看」中重新打开「显示桌面图标」。
- 可单独使用。检测到 [时隙 DayEdge](https://github.com/pythonwalden/dayedge) 时，为时间条留出位置，并按默认自习时段逐分钟调整分类布局。时隙的手动预览或自定义时间表可能与避让位置有偏差。

## 从源码构建

在 64 位 Windows 的 PowerShell 中执行下面的命令。构建脚本使用系统自带的 .NET Framework C# 编译器和 WPF，无需下载 NuGet 包。

```powershell
.\build.ps1
.\test.ps1
```

测试使用固定示例数据，不隐藏桌面图标。它检查边缘触发、跨区移动、分类渲染、搜索、收起，以及一天 1,440 个分钟值对应的标签间距，并生成 `preview.png` 和 `test.log`。

[MIT 许可证](LICENSE)
