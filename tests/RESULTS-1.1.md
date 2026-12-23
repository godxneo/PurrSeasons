# 四时湖畔 1.1 · Windows 验收

2026-12-21 · [独立应用](../../deliveries/season-window-1.1/四时湖畔.exe) · [视频](../../deliveries/season-window-1.1/四时湖畔预览.mp4) · [各语言界面](../../deliveries/season-window-1.1/六种语言.png) · [月历壁纸](../../deliveries/season-window-1.1/壁纸月历.png)

## 本机验证

Windows 11 26H2，系统内部版本 26300.10253，PowerShell 7 与系统 .NET Framework C# 编译器。交付文件 1.1.0.0，16,892,928 字节，未做发行签名。从交付目录启动后检查到「四时湖畔」主窗口响应正常。未替用户打开登录启动选项。

主程序和交付副本的 SHA-256 均为 `D336D1028DF12646BFA6721D2F23B851416A359BAE99BE49A983B11BF536FA2A`，与随附校验文件一致。

| 检查 | 结果 | 覆盖 |
| --- | --- | --- |
| `build.ps1 -Test -Publish` | 372 项通过 | 两个半球的月份映射、月底跨月、手动和轮播、偏好、六景渲染与动效、合成声音的峰值与间歇、时钟、天气、六种语言控件和月历 |
| `Checks.exe window` | 7 项通过，静音 waveOut 成功 | 隐藏窗口在普通、置顶小窗、超宽全屏、恢复、最小化及继续轮播间切换并退出 |
| `Checks.exe audio` | 27 项通过 | 合成静音 WAV、MP3、M4A、FLAC、AAC、WMA，含多语言路径、去重、失效文件、暂停恢复、歌单保存和清空后源文件仍在 |
| `Checks.exe desktop` | 通过 | 实际资源管理器桌面双屏挂载，检查图标层级、显示尺寸、WPF 渲染、托盘收起及调回、固定月历、切换至英语后重新挂载及退出 |
| `Checks.exe preview` | 通过 | FFprobe 确认 H.264、AAC 均为 24 秒，视频 1280 × 720、24 帧每秒、576 帧。抽取六景画面检查。素材来自程序自身渲染和合成器，使用演示日期及时间 |

- 当前双屏识别为 raised 模式，程序报告的视图尺寸为 2194 × 1371 和 3440 × 1440。使用程序自身窗口层级与渲染状态检查，未记录私人桌面。操作入口在托盘和控制窗口，底层月历只读。取消固定另在六种语言的视图检查中验证。
- 通过六种语言的布局拼图检查月历、空歌单和设置面板。语言识别涵盖香港繁中、西语地区及英文回退，未做母语用户评审。简繁中文节气以东八区日历计算，用[香港天文台公历与农历对照表](https://www.hko.gov.hk/tc/gts/time/conversion.htm)对应的 2024 至 2028 年节气日期作回归样本。南半球只切换季节和模拟天气，不改日期或农历。
- 对照[调研和建议](../../research/四时湖畔-市场调研-2026-12-21.md)，本轮优先落实桌面可用性、低干扰、语言、月历、昼夜变化和独立音乐。桌面实现参考 [Windows 窗口关系](https://learn.microsoft.com/en-us/windows/win32/winmsg/window-features)及 [Lively 的桌面兼容性问题记录](https://github.com/lively-community/lively/issues/2074)。资源管理器内部窗口结构有版本差异。挂载失败时保留控制窗口。

## 复测

在 `season-window` 中执行。除额外五种音频样本与预览视频需要 FFmpeg 外，应用构建、WAV 测试和桌面验证可以离线完成。最后的桌面检查会短暂挂载真实壁纸并自动收回。

```powershell
./build.ps1 -Test -Publish
./build/Checks.exe window
New-Item -ItemType Directory -Path build/playback -Force | Out-Null
foreach ($ext in 'mp3','m4a','flac','aac','wma') {
    ffmpeg -hide_banner -loglevel error -f lavfi -i anullsrc=r=44100:cl=mono -t 5 -y "build/playback/silent.$ext"
}
./build/Checks.exe audio
./build/Checks.exe preview
./build/Checks.exe desktop
```

## 边界与留存

未在 Windows 10、其他资源管理器版本、不同显卡或电池供电环境验证。未逐一人工拖动图标、执行桌面右键菜单操作、真实重登系统、测试长时间功耗或全屏游戏。音频使用静音文件与合成信号，未读取私人歌曲，也未验收实体扬声器音色。六幅同构图之间采用渐变，光照和天气由程序绘制。尚无试用留存或付费转化结果。

1.0 的源码、说明、测试和交付物保留于 `handover/before-season-1.1/files`。原交付目录 5 个文件均与该副本逐一核对，旧版 EXE 的 SHA-256 为 `35CFA986500F54390DCAAB36FBFD8929BBD52CC1817543A2308CE2C651D93F09`。未改动安卓源码、未重新构建 APK、未运行模拟器和手机真机测试。0.5.1 主 APK 的 SHA-256 保持 `C8D24780F57BC457940740090F0232F2B42EA5C2A7ED229BA531A57927BFB1B9`。
