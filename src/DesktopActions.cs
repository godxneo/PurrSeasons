using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using Microsoft.Win32;
using Forms=System.Windows.Forms;
using Drawing=System.Drawing;

namespace Lakeside
{
    // The only action writing this setting is the user's explicit click on "At sign-in".
    internal static class LaunchOnLogin
    {
        const string Key=@"Software\Microsoft\Windows\CurrentVersion\Run", Name="FourSeasonsLake";
        static string Command {get {return "\""+Forms.Application.ExecutablePath+"\" --wallpaper";}}
        internal static bool Enabled
        {
            get {
                try {
                    using(var key=Registry.CurrentUser.OpenSubKey(Key))
                        return key!=null && string.Equals(key.GetValue(Name) as string,Command,StringComparison.OrdinalIgnoreCase);
                }
                catch(UnauthorizedAccessException) { return false; }
                catch(System.Security.SecurityException) { return false; }
                catch(System.IO.IOException) { return false; }
            }
        }

        internal static bool Set(bool enabled)
        {
            try {
                using(var key=Registry.CurrentUser.CreateSubKey(Key))
                {
                    if(key==null) return false;
                    var old=key.GetValue(Name);
                    if(old!=null && !string.Equals(old as string,Command,StringComparison.OrdinalIgnoreCase)) return false;
                    if(enabled) key.SetValue(Name,Command);
                    else key.DeleteValue(Name,false);
                    return true;
                }
            }
            catch(UnauthorizedAccessException) { return false; }
            catch(System.Security.SecurityException) { return false; }
            catch(System.IO.IOException) { return false; }
        }
    }

    internal sealed partial class LakeWindow
    {
        internal Desktop deskLayer;
        bool onBattery;
        double inspectAt;
        int failures;
        Forms.NotifyIcon tray;
        Drawing.Icon trayImage;
        internal string DesktopError {get;private set;}

        void Item(Forms.ContextMenuStrip menu,string caption,Action action)
        {
            menu.Items.Add(Words.T(caption),null,delegate { Dispatcher.BeginInvoke(action); });
        }

        void RegisterTray()
        {
            var menu=new Forms.ContextMenuStrip();
            Item(menu,"打开控制窗口",ReturnToWindow);
            menu.Items.Add(new Forms.ToolStripSeparator());
            Item(menu,"月历",delegate { ReturnToWindow(); View.Open(false); View.ShowMonth(); });
            Item(menu,"我的音乐",delegate { ReturnToWindow(); View.Open(false); View.ShowPlayer(); });
            Item(menu,"播放或暂停",delegate {
                if(View.Player.Count==0) { ReturnToWindow(); View.Open(false); View.ShowPlayer(); }
                else View.Player.TogglePlay();
            });
            Item(menu,"下一首",delegate { if(View.Player.Count>0) View.Player.Next(); });
            Item(menu,"切换环境音",View.ToggleSound);
            menu.Items.Add(new Forms.ToolStripSeparator());
            Item(menu,"检查更新",delegate {
                try { System.Diagnostics.Process.Start("https://github.com/godxneo/PurrSeasons/releases/latest"); }
                catch(Exception ex) { Diagnostics.Log("update check failed: "+ex.GetType().Name); }
            });
            Item(menu,"复制诊断信息",delegate {
                try
                {
                    Forms.Clipboard.SetText(Diagnostics.Summary());
                    tray.ShowBalloonTip(3000,Title,Words.T("诊断信息已复制，可粘贴到反馈中。"),Forms.ToolTipIcon.Info);
                }
                catch(Exception ex) { Diagnostics.Log("copy diagnostics failed: "+ex.GetType().Name); }
            });
            Item(menu,"停用壁纸",delegate { if(deskLayer!=null) ToggleWallpaper(); });
            Item(menu,"退出",Close);
            trayImage=Drawing.Icon.ExtractAssociatedIcon(Forms.Application.ExecutablePath);
            tray=new Forms.NotifyIcon { Text=Title, Icon=trayImage??Drawing.SystemIcons.Application, ContextMenuStrip=menu };
            tray.MouseDoubleClick+=delegate(object sender,Forms.MouseEventArgs e) {
                if(e.Button==Forms.MouseButtons.Left) Dispatcher.BeginInvoke(new Action(ReturnToWindow));
            };
            tray.BalloonTipClicked+=delegate { Dispatcher.BeginInvoke(new Action(ReturnToWindow)); };
            tray.Visible=true;
        }

        void RemoveDesktop()
        {
            if(tray!=null)
            {
                var menu=tray.ContextMenuStrip;
                tray.Visible=false;
                tray.Dispose(); tray=null; menu.Dispose();
                if(trayImage!=null) { trayImage.Dispose(); trayImage=null; }
            }
            if(deskLayer!=null)
            {
                var old=deskLayer; deskLayer=null;
                old.Dispose();
            }
        }

        void UpdateButtons()
        {
            bool active=deskLayer!=null;
            View.Find<TextBlock>("DeskText").Text=Words.T(active?"停用壁纸":"设为壁纸");
            var desk=View.Button("Wallpaper");
            desk.ToolTip=Words.T(active?"停用壁纸":"设为动态壁纸，双击托盘图标返回 (W)");
            AutomationProperties.SetName(desk,(string)desk.ToolTip);
            foreach(string key in new[]{"Quit","Minimize"})
            {
                var b=View.Button(key);
                b.ToolTip=Words.T(active?"收起到托盘":key=="Quit"?"关闭":"最小化");
                AutomationProperties.SetName(b,(string)b.ToolTip);
            }
        }

        internal void ToggleWallpaper(bool collapse=true)
        {
            failures=0;
            DesktopError=null;
            View.Open(false);
            if(deskLayer!=null)
            {
                RemoveDesktop(); UpdateButtons(); ReturnToWindow(); Changed();
                return;
            }
            if(Mini || Full) Switch(false,false);
            try
            {
                deskLayer=new Desktop();
                deskLayer.Start(View);
                Diagnostics.Log("wallpaper on: "+deskLayer.Layout);
                RegisterTray();
                UpdateButtons();
                if(collapse)
                {
                    ToTray();
                    if(settingsFile!=null) try {
                        tray.ShowBalloonTip(3000,Words.T("壁纸模式已开启"),
                            Words.T("双击托盘图标打开控制窗口，右键可以停用壁纸或退出。"),Forms.ToolTipIcon.Info);
                    } catch(System.ComponentModel.Win32Exception) { }
                }
            }
            catch(Exception ex)
            {
                Diagnostics.Log("wallpaper failed: "+ex.GetType().Name+" "+ex.Message+" ("+ex.HResult.ToString("X8")+")");
                DesktopError=ex.Message;
                RemoveDesktop(); UpdateButtons(); ReturnToWindow();
                if(settingsFile!=null)
                {
                    string detail=ex is InvalidOperationException && ex.Source==typeof(Desktop).Assembly.GetName().Name
                        ? Words.T(ex.Message) : ex.GetType().Name;
                    MessageBox.Show(this,Words.T("壁纸未启用，原桌面已保留。")+"\n"+detail+" ("+ex.HResult.ToString("X8")+")",Title);
                }
            }
            Changed();
        }

        internal void ReturnToWindow()
        {
            if(!IsVisible) Show();
            if(WindowState==WindowState.Minimized) WindowState=WindowState.Normal;
            Activate();
            Wake();
            Changed();
        }

        void ToTray()
        {
            if(deskLayer==null) return;
            View.Open(false);
            if(Full || Mini) Switch(false,false);
            View.Settings.Save(settingsFile);
            Hide(); Schedule();
        }

        // Explorer can replace the entire wallpaper host during a display change.
        void CheckDesktop()
        {
            onBattery=Forms.SystemInformation.PowerStatus.PowerLineStatus==Forms.PowerLineStatus.Offline;
            if(deskLayer!=null)
            {
                try
                {
                    if(!deskLayer.Inspect())
                    {
                        Diagnostics.Log("desktop layer changed; remounting");
                        deskLayer.Dispose();
                        deskLayer=new Desktop();
                        deskLayer.Start(View);
                    }
                    failures=0;
                }
                catch(Exception ex)
                {
                    DesktopError=ex.Message;
                    if(++failures>=3)
                    {
                        RemoveDesktop(); UpdateButtons(); ReturnToWindow();
                        if(settingsFile!=null) MessageBox.Show(this,Words.T("桌面图层发生变化，已返回窗口模式。"),Title);
                    }
                    else
                    {
                        deskLayer.Dispose();
                        deskLayer=new Desktop();
                    }
                }
                Mix();
            }
            Schedule();
        }
    }
}
