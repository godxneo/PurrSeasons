# 四时湖畔 Windows 1.2 验收

2026-12-21 · [单文件应用](../../deliveries/season-window-1.2/四时湖畔.exe) · [枝条演示](../../deliveries/season-window-1.2/四季树影.mp4) · [设置](../../deliveries/season-window-1.2/树枝摇曳设置.png)

## 壁纸报错的原因及修复

用户提供的对话框来自 1.1 的通用异常处理。原先隐藏控制窗口的测试虽然通过，却没有证明正常前台窗口的坐标与桌面一致。为复现问题，新增 `tests/ReleaseCheck.cs`，在独立测试配置中加载交付的 EXE，创建普通控制窗口并通过 WPF 按钮的 Invoke 接口启用、调回和停用壁纸。

- 1.1 原文件复测失败。图标层和壁纸层次正确，但副屏物理分辨率为 2560 × 1600，控制窗口使用的逻辑尺寸为 2194 × 1371。旧版把逻辑尺寸传入资源管理器的坐标环境创建子窗口，在原控制窗口环境中回读仅 1881 × 1175，触发了位置检查，继而撤回两屏。报错文字误导用户去检查资源管理器。
- 1.2 改为在壁纸宿主的 DPI 上下文中枚举屏幕、映射坐标、放置窗口并核对实际范围，结束后恢复调用线程的原上下文。保留图标前后关系和尺寸验证。参考微软的 [SetThreadDpiAwarenessContext](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setthreaddpiawarenesscontext)、[GetWindowRect](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getwindowrect) 和 [EnumDisplayMonitors](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-enumdisplaymonitors) 说明。
- 同一按钮复测通过。另用逐显示器坐标读出两个渲染窗口物理边界，副屏从 (−2560, 0) 到 (0, 1600)，主屏从 (0, 0) 到 (3440, 1440)，图标层在二者上方。使用单文件交付版 `--wallpaper` 独立启动后，间隔 4 秒进行两次检查，两屏各自的容器与渲染窗口均可见且完整覆盖。保留运行，未修改系统原壁纸和登录启动设置。

## 复测证据

Windows 11 26H2，.NET Framework WPF，PowerShell 7。在 `season-window` 执行下列命令。桌面测试临时创建真实壁纸层，使用本程序及独立测试配置，不采集私人桌面内容。

| 入口 | 结果 |
| --- | --- |
| `./build.ps1 -Test -Publish` | 374 项基础检查通过，包含旧动效关闭时的迁移、新配置独立读写及六种语言布局。另外运行 54 项树枝检查 |
| `./build/Checks.exe wind` | 六景逐景比较枝端、树根与远景。环境特效关闭时枝端变化，树根与左侧远景采样区保持稳定。核对静止模式、初始材质亮度及点击后的运动差异。独立运行与发布构建均为 54 项通过 |
| `./build/Checks.exe window` | 7 项通过，静音 waveOut、置顶小窗、全屏、还原、最小化、恢复正常 |
| `./build/Checks.exe audio` | 27 项通过，使用原有的六种合成静音样本，未读取私人歌曲 |
| `./build/Checks.exe desktop` | 双屏挂载、月历固定、切换语言、停用通过。报告 2560 × 1600 和 3440 × 1440 |
| `./build/ReleaseCheck.exe "../deliveries/season-window-1.2/四时湖畔.exe"` | 正式界面点击路径、托盘调回、树冠可见和两屏物理尺寸检查通过。用 1.1 原版可在本机复现原问题 |
| `./build/Checks.exe tree` | 使用同版渲染代码制作 24 秒无声演示，每景 4 秒，时钟、控制栏与环境特效关闭，阵风，樱花与落叶场景额外触发枝梢回弹。FFprobe 确认 H.264、1280 × 720、24 帧每秒、576 帧 |

## 交付及边界

交付版 1.2.0.0 共 16,908,800 字节，未做发行签名。主程序、交付副本和校验文件 SHA-256 一致，为 `F375CACBEFD5C39C721E9A76C057A321B7F9A2FAB681DBDF5F527548749EBD54`。

四组枝条骨骼和 21 处枝梢支点带动原画中的树冠，树根、猫和湖岸不参与树的运动。树态仍为六个季节阶段，未模拟每天逐叶生长。树冠轮廓来自原画颜色与位置，在大风时局部细枝边缘可能有轻微色差。尚未验证 Windows 10、其他外壳版本、插拔显示器、不同显卡、游戏全屏或长期耗电。窗口检查依据图层与渲染几何，未代替用户操作桌面文件。

修改前的源码、1.1 交付目录与文档位于 `handover/before-season-1.1.1`。原 1.1 主程序和 Android 0.5.1 主 APK 校验值均保持不变。未修改安卓工程、未进行安卓构建、模拟器或手机真机测试。
