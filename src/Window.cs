using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shell;
using System.Windows.Threading;
using Screen=System.Windows.Forms.Screen;

namespace Lakeside
{
    internal sealed partial class LakeWindow : Window
    {
        internal LakeView View { get; private set; }
        readonly string settingsFile;
        readonly bool firstRun;
        internal bool SuppressGuide;
        readonly Soundscape sound;
        readonly DispatcherTimer timer=new DispatcherTimer(DispatcherPriority.Background);
        readonly Stopwatch watch=new Stopwatch();
        readonly WindowChrome style=new WindowChrome { CaptionHeight=0, GlassFrameThickness=new Thickness(0),
            ResizeBorderThickness=new Thickness(6), CornerRadius=new CornerRadius(0), UseAeroCaptionButtons=false };
        Rect saved;
        internal bool Mini { get; private set; }
        internal bool Full { get; private set; }
        double last, activity;
        Point down, cursor,clockOrigin;
        bool dragging, clockDrag, movedClock;

        internal LakeWindow(string file)
        {
            WindowStyle=WindowStyle.None;
            ResizeMode=ResizeMode.CanResize;
            WindowChrome.SetWindowChrome(this,style);
            Background=Brushwork.Ink("243C48");
            Rect desk=SystemParameters.WorkArea;
            double w=Math.Min(1280, Math.Min(desk.Width*.86,desk.Height*1.48));
            MinWidth=Math.Min(745,w);
            MinHeight=Math.Min(422,w*.5625);
            Width=w; Height=w*.5625;
            WindowStartupLocation=WindowStartupLocation.CenterScreen;
            settingsFile=file;
            firstRun=file!=null && !System.IO.File.Exists(file);
            var settings=Preferences.Read(file);
            sound=new Soundscape();
            InstallView(settings);
            PreviewKeyDown+=KeyboardAction;
            PreviewMouseLeftButtonDown+=Press;
            PreviewMouseLeftButtonUp+=Release;
            PreviewMouseMove+=Move;
            PreviewMouseRightButtonDown+=delegate { View.Open(!View.Popup); Wake(); };
            Loaded+=delegate {
                if(firstRun && !SuppressGuide && !View.Settings.Guide)
                {
                    View.Settings.Guide=true;
                    View.Settings.Save(settingsFile);
                    MessageBox.Show(this,Words.T("欢迎来到湖边。按 W 把风景设为壁纸，之后双击系统托盘里的白猫图标就能找回控制窗口。按 C 看月历，按 L 放自己的音乐，右键托盘图标可以停用壁纸或退出。"),Title);
                }
                watch.Start(); Wake(); Changed();
                timer.Tick+=Update;
                timer.Start();
            };
            StateChanged+=delegate {
                if(WindowState==WindowState.Minimized && deskLayer==null) timer.Stop();
                else { last=watch.Elapsed.TotalSeconds; Wake(); timer.Start(); }
                Changed();
            };
            Activated+=delegate { Schedule(); };
            Deactivated+=delegate { Schedule(); };
            Closed+=delegate {
                timer.Stop(); RemoveDesktop(); View.Changed-=Changed;
                View.Player.Dispose(); sound.Dispose(); View.Settings.Save(settingsFile);
            };
        }

        void InstallView(Preferences settings)
        {
            Lang.Use(settings.Language);
            Title=Words.T("猫见四季");
            View=new LakeView(settings, DateTime.Now,false,settingsFile);
            Content=View.Root;
            View.Changed+=Changed;
            View.Button("Quit").Click+=delegate { if(deskLayer!=null) ToTray(); else Close(); };
            View.Button("Minimize").Click+=delegate { if(deskLayer!=null) ToTray(); else WindowState=WindowState.Minimized; };
            View.Button("Full").Click+=delegate { Switch(false,!Full); };
            View.Button("Mini").Click+=delegate { Switch(!Mini,false); };
            View.Button("Wallpaper").Click+=delegate { ToggleWallpaper(); };
            var launch=View.Find<CheckBox>("Launch");
            launch.IsChecked=settingsFile!=null && LaunchOnLogin.Enabled;
            launch.Click+=delegate {
                if(settingsFile==null || !LaunchOnLogin.Set(launch.IsChecked==true))
                {
                    launch.IsChecked=settingsFile!=null && LaunchOnLogin.Enabled;
                    if(settingsFile!=null) MessageBox.Show(this,Words.T("无法更新登录启动设置"),Title);
                }
            };
            View.LanguageChosen+=delegate(int id) {
                Dispatcher.BeginInvoke(new Action(delegate { ChangeLanguage(id); }));
            };
        }

        internal void ChangeLanguage(int language)
        {
            if(language==View.Settings.Language || !IsLoaded) return;
            var settings=View.Settings;
            settings.Language=language;
            var active=deskLayer!=null;
            RemoveDesktop();
            View.Changed-=Changed;
            View.Player.Dispose();
            settings.Save(settingsFile);
            InstallView(settings);
            View.WindowMode(Mini,Full);
            if(active) ToggleWallpaper(false);
            View.Open(true);
            Changed();
        }

        void Changed()
        {
            Topmost=Mini || View.Settings.Pin;
            if(deskLayer!=null) deskLayer.Sync(View);
            Mix();
            Schedule();
        }

        void Mix()
        {
            bool suspended=deskLayer==null?WindowState==WindowState.Minimized:deskLayer.Fullscreen && !IsVisible;
            View.Player.Suspend(suspended);
            var p=View.Settings;
            sound.Set(View.Year.Current,p.Sound && !suspended ? (View.Player.Playing?p.Volume/4:p.Volume):0);
        }

        void Schedule()
        {
            double ms=View.Settings.Motion || View.Settings.Cat>=2 || View.Fading ? (IsActive && !Mini?33:50) :
                View.Year.Display==Mode.Tour?100:450;
            if(View.Settings.Eco || onBattery) ms=Math.Max(100,ms);
            if(!IsVisible && deskLayer!=null) ms=deskLayer.Covered?500:Math.Max(ms,55);
            if(timer.Interval.TotalMilliseconds!=ms) timer.Interval=TimeSpan.FromMilliseconds(ms);
        }

        void Wake()
        {
            activity=watch.Elapsed.TotalSeconds;
            View.Reveal(true);
            Cursor=null;
        }

        void Update(object sender,EventArgs args)
        {
            double t=watch.Elapsed.TotalSeconds;
            if(t>=inspectAt) { inspectAt=t+1.4; CheckDesktop(); }
            DateTime now=DateTime.Now;
            double dt=Math.Min(.55,t-last);
            bool visible=IsVisible && WindowState!=WindowState.Minimized;
            if(visible || deskLayer==null || !deskLayer.Covered) View.Tick(now,dt,visible);
            if(deskLayer!=null && !deskLayer.Covered) deskLayer.Frame(now,dt);
            last=t;
            if(visible && (Mini || Full || View.Settings.Cat>=2) && t-activity>2.6 && !View.Popup &&
                !View.Find<Grid>("Toolbar").IsMouseOver && !View.Find<Grid>("Bar").IsMouseOver)
            {
                View.Reveal(false);
                if(Full && IsMouseOver) Cursor=Cursors.None;
            }
            if(sound.Unavailable && View.Settings.Sound)
            {
                View.Settings.Sound=false;
                View.Refresh();
                View.Button("Audio").ToolTip=Words.T("暂时无法播放，请检查声音输出后重试");
                if(visible) View.Open(true);
                View.Find<CheckBox>("Music").Content=Words.T("请检查声音输出设备");
            }
        }

        internal void Switch(bool mini,bool fullscreen)
        {
            if(!Mini && !Full) saved=new Rect(Left,Top,ActualWidth,ActualHeight);
            var source=(HwndSource)PresentationSource.FromVisual(this);
            var screen=Screen.FromHandle(source.Handle);
            var bounds=fullscreen?screen.Bounds:screen.WorkingArea;
            var monitor=Rect.Transform(new Rect(bounds.X,bounds.Y,bounds.Width,bounds.Height),
                source.CompositionTarget.TransformFromDevice);
            Mini=mini; Full=fullscreen;
            WindowChrome.SetWindowChrome(this,Full||Mini?null:style);
            ResizeMode=Full||Mini?ResizeMode.CanMinimize:ResizeMode.CanResize;
            MinWidth=Full||Mini?0:Math.Min(745,saved.Width);
            MinHeight=Full||Mini?0:Math.Min(422,saved.Height);
            var rect=saved;
            if(Full) rect=monitor;
            if(Mini)
            {
                double w=Math.Min(486,monitor.Width*.45);
                rect=new Rect(monitor.Right-w-22,monitor.Bottom-w*.5625-22,w,w*.5625);
            }
            Left=rect.Left; Top=rect.Top; Width=rect.Width; Height=rect.Height;
            View.WindowMode(Mini,Full);
            Wake();
            Changed();
        }

        bool OverControls()
        {
            return View.Find<Grid>("Toolbar").IsMouseOver || View.Find<Grid>("Bar").IsMouseOver ||
                View.Find<Grid>("Options").IsMouseOver || View.Find<Grid>("Flyout").IsMouseOver;
        }

        void Press(object sender,MouseButtonEventArgs e)
        {
            Wake();
            if(OverControls()) return;
            Focus();
            if(View.Popup) { View.Open(false); return; }
            var clock=View.Find<Grid>("Poem");
            down=e.GetPosition(this);
            if(clock.IsMouseOver)
            {
                clockOrigin=new Point(clock.Margin.Left,clock.Margin.Top);
                clockDrag=true; movedClock=false;
                CaptureMouse(); e.Handled=true;
                return;
            }
            if(e.ClickCount==2) { Switch(false,!Full); return; }
            dragging=true;
        }

        void Move(object sender,MouseEventArgs e)
        {
            Point p=e.GetPosition(this);
            if(p==cursor) return;
            cursor=p; Wake();
            if(clockDrag && e.LeftButton==MouseButtonState.Pressed)
            {
                if((p-down).Length>4 || movedClock)
                {
                    movedClock=true;
                    View.ShiftClock(clockOrigin,p-down);
                }
                return;
            }
            if(!dragging || Full || e.LeftButton!=MouseButtonState.Pressed) return;
            if((p-down).Length>5)
            {
                dragging=false;
                DragMove();
            }
        }

        void Release(object sender,MouseButtonEventArgs e)
        {
            if(clockDrag)
            {
                clockDrag=false; ReleaseMouseCapture();
                if(movedClock) Changed(); else View.ShowMonth();
                e.Handled=true;
                return;
            }
            if(dragging && (down-e.GetPosition(this)).Length<=5)
            {
                var point=e.GetPosition(View.Find<Grid>("Lake"));
                if(View.Settings.Motion) View.Air.Touch(point);
                else View.Cat.Touch(point);
            }
            dragging=false;
        }

        void KeyboardAction(object sender,KeyEventArgs e)
        {
            Wake();
            if(View.Find<ComboBox>("Languages").IsDropDownOpen) return;
            if(e.Key==Key.Escape)
            {
                if(View.Popup) View.Open(false);
                else if(Full || Mini) Switch(false,false);
                e.Handled=true;
                return;
            }
            if(Keyboard.Modifiers!=ModifierKeys.None) return;
            if(View.Find<Grid>("Flyout").IsKeyboardFocusWithin && (e.Key==Key.Space || e.Key==Key.Left || e.Key==Key.Right)) return;
            if(e.OriginalSource is Slider && (e.Key==Key.Left || e.Key==Key.Right)) return;
            if(e.Key==Key.Space && e.OriginalSource is ToggleButton) return;
            if(e.IsRepeat && e.Key!=Key.Left && e.Key!=Key.Right) return;
            switch(e.Key)
            {
                case Key.W: ToggleWallpaper(); break;
                case Key.C: View.ShowMonth(); break;
                case Key.L: View.ShowPlayer(); break;
                case Key.A: View.Automatic(DateTime.Now); break;
                case Key.Space: View.Tour(); break;
                case Key.M: View.ToggleSound(); break;
                case Key.Left: View.Step(-1); break;
                case Key.Right: View.Step(1); break;
                case Key.P: Switch(!Mini,false); break;
                case Key.F11: Switch(false,!Full); break;
                case Key.D1: case Key.D2: case Key.D3: case Key.D4: case Key.D5: case Key.D6:
                    View.Select((Scene)(e.Key-Key.D1),Mode.Manual);
                    break;
                default: return;
            }
            e.Handled=true;
        }
    }

    internal static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            Diagnostics.Enabled=true;
            Diagnostics.Log("start version="+Diagnostics.Version+" args="+string.Join(" ",args));
                bool fresh;
            using(var signal=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,
                @"Local\FourSeasonsLake.Open.13",out fresh))
            {
                if(!fresh) { signal.Set(); return; }
                var app=new Application();
                string file=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "FourSeasonsLake","view.ini");
                var win=new LakeWindow(file);
                bool desktop=args.Length==1 && args[0]=="--wallpaper";
                if(desktop)
                {
                    win.SuppressGuide=true;
                    win.ShowActivated=false;
                    win.Opacity=0;
                    win.ContentRendered+=OnReady;
                }
                var registration=System.Threading.ThreadPool.RegisterWaitForSingleObject(signal,
                    delegate { app.Dispatcher.BeginInvoke(new Action(win.ReturnToWindow)); },null,-1,false);
                try { app.Run(win); }
                finally { registration.Unregister(null); }
            }
        }

        static void OnReady(object sender,EventArgs args)
        {
            var win=(LakeWindow)sender;
            win.ContentRendered-=OnReady;
            win.ToggleWallpaper();
            win.Opacity=1;
        }
    }
}
