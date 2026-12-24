# PurrSeasons | 猫见四季

![PurrSeasons cover](assets/PurrSeasons-cover.jpg)

![Six seasons of the same lake](assets/PurrSeasons-six-seasons.gif)

Watch a white cat follow the seasons across six views of the same lake. Pin a calendar to your wallpaper, or play your own music while the cat strolls by.

## One lake, four seasons and a white cat

Watch a white cat chase cherry petals in spring and maple leaves in fall. Six illustrated views bring the same lakeside scene to your Windows desktop throughout the year. The six views are Early buds (March), Cherry blossom (April–May), Summer cicadas (June–August), Autumn maples (September–October), Falling leaves (November) and Winter snow (December–February).

**Follow the seasons:** Let the scene follow your local calendar or keep a favorite view. The hemisphere is detected from your system region automatically, so seasons are right in both hemispheres.

**Meet the lakeside cat:** In Calm mode the cat strolls along the shore, then rests under the tree. Choose Sit or Hide when you need a quieter desktop.

**Keep the month in sight:** Pick a date to preview its season. Use the pin to keep this month's calendar on the wallpaper.

**Play your own music:** Add local songs or a folder, then play on repeat or shuffle. Switch sounds like cicadas and falling leaves on or off.

Works offline in six interface languages: Simplified Chinese, Traditional Chinese, English, Japanese, Korean and Spanish. Designed for Windows 10 or 11 with .NET Framework 4.8 or later.

[Download the latest Windows release](https://github.com/godxneo/PurrSeasons/releases/latest)

## Requirements

Windows 10 or 11 with .NET Framework 4.8 or later.

## Quick start

Extract the Windows ZIP and open `猫见四季.exe`. The build is unsigned; verify the source before running it. If Windows SmartScreen appears, choose More info → Run anyway. SHA-256 of `猫见四季.exe` in v1.4.0: `892303D0A1F5EFFCFDA4062036B0AD845D6F8D9E6A46D4193A3853686F2672A2`.

Choose a view with keys 1–6, or press A to follow the seasons. Press W to set the wallpaper.

Double-click the white cat at sunset in the system tray to bring back the controls. Press C for the calendar or L for local music. Click the sliders icon to switch languages. Right-click the tray icon to turn off the wallpaper or quit.

## Good to know

- **Multiple monitors:** Each display gets its own wallpaper surface, under the desktop icons.
- **Diagnostics:** Right-click the tray icon to copy diagnostics for a bug report, or check for updates manually. The app itself stays fully offline.
- **Performance:** Animation pauses on displays covered by a fullscreen app. Eco mode and running on battery lower the frame rate.
- **Start at sign-in:** Optional and off by default; enable "At sign-in" in the controls if you want the wallpaper back after signing in.
- **Portable:** No installer. Settings live in `%LocalAppData%\FourSeasonsLake\view.ini`; to uninstall, turn off sign-in start, quit from the tray, then delete the app and that settings folder.
- **Privacy:** Works fully offline. Your music and playlist stay on your computer.

## License

Source code is MIT licensed. The scene illustrations, promotional covers, icon and animated white-cat assets are © 2026 godxneo, all rights reserved; they are included for building and personal use, and may not be redistributed or used in other products without permission. See [LICENSE](LICENSE) and [ASSETS-LICENSE.md](ASSETS-LICENSE.md).

## Build from source

On Windows with the .NET Framework C# compiler, run `.\build.ps1 -Test -Publish` from the repository root. The normal build embeds `assets/companion.bin`.

---

## 中文

![猫见四季中文宣传封面](assets/PurrSeasons-cover-zh.jpg)

桌面有四季，湖边有只猫。春天追花瓣，秋天扑枫叶。把同一片湖的六种风景放上 Windows 桌面，看看白猫今天走到了哪里。

**跟着日历换季：** 按本地日期自动换景，也可以把喜欢的季节留下来。南北半球按系统地区自动判断，季节自动对齐，无需手动切换。

**让白猫自在走动：** 悠闲模式下，白猫沿岸走一圈，再回树下休息。专心工作时，可以让它静坐或隐藏。

**把月历放在手边：** 打开月历，选一天预览那时的湖景。点图钉把当月月历固定在桌布上。

**播放自己的音乐：** 添加本地歌曲或文件夹，循环或随机播放。蝉鸣、落叶等环境音可以单独开关。

猫见四季让一只白猫陪你看同一片湖的六个季节画面。可以将日历放在壁纸上，也可以播放电脑上的本地音乐。应用可离线使用。

[下载最新 Windows 版本](https://github.com/godxneo/PurrSeasons/releases/latest)

需要 Windows 10 或 11，以及 .NET Framework 4.8 或更新版本。解压 ZIP 后打开 `猫见四季.exe`。此构建未签名，运行前请确认来源。若出现 Windows SmartScreen 拦截，点「更多信息 → 仍要运行」。

按 1–6 选择画面，按 A 跟随季节，按 W 设置壁纸。按 C 打开日历，按 L 播放本地音乐。点滑杆图标切换语言。

双击系统托盘里的夕阳白猫图标可找回控制界面；右键图标可关闭壁纸或退出。

**多显示器与性能：** 每块屏幕都有独立的壁纸图层，位于桌面图标下方；全屏应用遮住的屏幕会暂停动画，省电模式和用电池时会自动降低帧率。开机自启可选、默认关闭，在控制界面里开启。程序免安装，设置保存在 `%LocalAppData%\FourSeasonsLake\view.ini`；卸载时先关闭自启、从托盘退出，再删掉程序和该设置文件夹即可。完全离线，音乐和歌单都只留在本机。

界面语言：简体中文、繁體中文、English、日本語、한국어、Español。六个画面依次是初芽（3月）、春樱（4–5月）、夏蝉（6–8月）、秋枫（9–10月）、落叶（11月）、冬雪（12–2月）。

**授权：** 源代码采用 MIT 许可证。六景插画、宣传封面、图标和白猫动画素材 © 2026 godxneo，保留所有权利；素材随仓库提供仅供构建和个人使用，未经许可不得再分发或用于其他产品。详见 [LICENSE](LICENSE) 与 [ASSETS-LICENSE.md](ASSETS-LICENSE.md)。

从源码构建：在有 .NET Framework C# 编译器的 Windows 上，于仓库根目录运行 `.\build.ps1 -Test -Publish`。普通构建会嵌入 `assets/companion.bin`。

---

## 日本語

季節とともに移ろう湖畔で、白猫が暮らす Windows 向けの動く壁紙です。初芽・春桜・夏蝉・秋楓・落葉・冬雪、同じ湖の六つの景色が暦に合わせて切り替わります。月カレンダーを壁紙に固定したり、パソコンの音楽や蝉・落ち葉などの環境音を流したりできます。完全オフラインで動作し、複数モニターにも対応しています。

[最新版をダウンロード](https://github.com/godxneo/PurrSeasons/releases/latest)

Windows 10 / 11 と .NET Framework 4.8 以降が必要です。ZIP を解凍して `猫见四季.exe` を開いてください。未署名ビルドのため、SmartScreen が出たら「詳細情報 → 実行」を選んでください。

ライセンス：ソースコードは MIT ライセンスです。風景イラスト、宣伝カバー、アイコン、白猫アニメーション素材は © 2026 godxneo、無断転載・他製品への利用は禁止です。詳しくは [LICENSE](LICENSE) と [ASSETS-LICENSE.md](ASSETS-LICENSE.md) をご覧ください。
