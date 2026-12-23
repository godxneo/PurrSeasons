using System;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Controls.Primitives;
using System.Windows.Shapes;

namespace Lakeside
{
    internal sealed class LakeView
    {
        internal readonly Grid Root;
        internal readonly Breeze Air = new Breeze();
        internal readonly Almanac Year = new Almanac();
        internal readonly Preferences Settings;
        internal readonly Button[] Buttons = new Button[6];
        internal event Action Changed;
        readonly Atmosphere sky = new Atmosphere();
        readonly bool background;
        internal readonly PlayerPanel Player;
        internal readonly MonthPanel Month;
        internal event Action<int> LanguageChosen;
        readonly Grid flyout;
        DateTime? preview;
        readonly Image still, next;
        internal readonly Companion Cat=new Companion();
        readonly Grid poem, options, chrome, stage;
        readonly Path progress;
        readonly Button auto, play;
        readonly CheckBox clock, motion, pin, sound;
        readonly Slider level;
        
        readonly Brush ink = Brushwork.Ink("253F46");
        readonly Brush green = Brushwork.Ink("326558");
        readonly Brush[] tones = {
            Brushwork.Ink("204543"), Brushwork.Ink("243F49"), Brushwork.Ink("143F47"),
            Brushwork.Ink("53392F"), Brushwork.Ink("463651"), Brushwork.Ink("233950") };
        readonly string[] sounds = { "春鸟", "春鸟", "蝉鸣", "秋叶", "秋叶", "冬铃" };
        string lastTime;
        Scene? shown;
        Mode? mode;
        double transition, seconds, lastRing=-1;
        bool updating, mini, full;
        internal bool Popup { get { return options.Visibility==Visibility.Visible || flyout.Visibility==Visibility.Visible; } }
        internal bool Fading { get { return next.Source!=null; } }
        internal T Find<T>(string name) where T:FrameworkElement { return (T)Root.FindName(name); }
        internal Button Button(string name) { return Find<Button>(name); }

        static string T(string zh) {return Words.T(zh);}
        static void Translated(DependencyObject root)
        {
            var e=root as FrameworkElement;
            if(e!=null)
            {
                if(e.ToolTip is string) e.ToolTip=T((string)e.ToolTip);
                var name=AutomationProperties.GetName(e);
                if(!string.IsNullOrEmpty(name)) AutomationProperties.SetName(e,T(name));
            }
            var t=root as TextBlock;
            if(t!=null && t.Text.Length>0) t.Text=T(t.Text);
            var c=root as ContentControl;
            if(c!=null && c.Content is string) c.Content=T((string)c.Content);
            foreach(var child in LogicalTreeHelper.GetChildren(root))
                if(child is DependencyObject) Translated((DependencyObject)child);
        }

        internal LakeView(Preferences settings,DateTime now,bool wallpaper=false,string file=null)
        {
            Settings = settings;
            background=wallpaper;
            using(var xaml=MediaFiles.Open("Lake.xaml")) Root=(Grid)XamlReader.Load(xaml);
            Translated(Root);
            Root.Language=XmlLanguage.GetLanguage(Lang.Culture.IetfLanguageTag);
            if(Lang.Id>=3 && Lang.Id<=4) Root.SetValue(TextElement.FontFamilyProperty,
                new FontFamily(Lang.Id==3?"Yu Gothic UI, Meiryo, Microsoft YaHei UI":"Malgun Gothic, Microsoft YaHei UI"));
            stage=Find<Grid>("Lake");
            stage.Children.Add(Cat);
            stage.Children.Add(sky);
            stage.Children.Add(Air);
            still=Find<Image>("Still"); next=Find<Image>("Next");
            Air.Pet=Cat.Touch;
            poem=Find<Grid>("Poem"); options=Find<Grid>("Options"); chrome=Find<Grid>("Chrome");
            flyout=Find<Grid>("Flyout");
            if(!background)
            {
                Player=new PlayerPanel(file);
                Month=new MonthPanel(now);
                Month.PinChanged+=delegate {
                    Settings.WallCalendar=!Settings.WallCalendar;
                    UpdatePin();
                    if(Changed!=null) Changed();
                };
                UpdatePin();
                Point down=new Point();
                Thickness origin=new Thickness();
                Month.Handle.MouseLeftButtonDown+=delegate(object sender,System.Windows.Input.MouseButtonEventArgs e) {
                    down=e.GetPosition(Root); origin=flyout.Margin;
                    Month.Handle.CaptureMouse(); e.Handled=true;
                };
                Month.Handle.MouseMove+=delegate(object sender,System.Windows.Input.MouseEventArgs e) {
                    if(!Month.Handle.IsMouseCaptured || e.LeftButton!=System.Windows.Input.MouseButtonState.Pressed) return;
                    var offset=e.GetPosition(Root)-down;
                    SetMonthPosition(origin.Left+offset.X,origin.Top+offset.Y);
                };
                Month.Handle.MouseLeftButtonUp+=delegate {
                    if(!Month.Handle.IsMouseCaptured) return;
                    Month.Handle.ReleaseMouseCapture(); if(Changed!=null) Changed();
                };
                Month.Dismiss+=delegate { Open(false); };
                Month.Preview+=Preview;
                Player.Dismiss+=delegate { Open(false); };
                Player.StateChanged+=delegate {
                    Button("Songs").ToolTip=Player.Playing?Player.TitleText:T("我的音乐")+" (L)";
                    if(!Player.IsVisible) Button("Songs").Background=Player.Playing?Brushwork.Ink("CDECDC"):Brushes.Transparent;
                    if(Changed!=null) Changed();
                };
            }
            else
            {
                chrome.Visibility=Visibility.Collapsed;
                Root.IsHitTestVisible=false;
                Month=new MonthPanel(now,true){ HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Top,Opacity=.93 };
                Root.Children.Add(Month);
            }
            progress=Find<Path>("Progress");
            auto=Button("Auto"); play=Button("Play");
            clock=Find<CheckBox>("ShowClock"); motion=Find<CheckBox>("Animations");
            pin=Find<CheckBox>("Pinned"); sound=Find<CheckBox>("Music");
            level=Find<Slider>("Level");
            var choices=Find<StackPanel>("Choices");
            for(int i=0;i<Buttons.Length;i++)
            {
                Scene scene=(Scene)i;
                var b=new Button { Width=92, Height=44, Margin=new Thickness(1,0,1,0), ToolTip=T(Almanac.Names[i])+"  ("+(i+1)+")" };
                AutomationProperties.SetName(b,T(Almanac.Names[i]));
                var stack=new StackPanel { Orientation=Orientation.Horizontal };
                stack.Children.Add(new Image { Source=Brushwork.Badge(scene),Width=25,Height=25 });
                stack.Children.Add(new TextBlock { Text=T(Almanac.Names[i]), FontSize=Lang.Id==5?14:15, Margin=new Thickness(6,0,0,0), VerticalAlignment=VerticalAlignment.Center });
                b.Content=stack;
                b.Click+=delegate { Select(scene,Mode.Manual); };
                choices.Children.Add(b);
                Buttons[i]=b;
            }
            auto.Click+=delegate { Automatic(DateTime.Now); };
            play.Click+=delegate { Tour(); };
            Button("Config").Click+=delegate { Open(options.Visibility!=Visibility.Visible); };
            Button("Calendar").Click+=delegate { ShowMonth(); };
            Button("Songs").Click+=delegate { ShowPlayer(); };
            Button("ResetClock").Click+=delegate { Settings.ClockX=Settings.ClockY=-1; Settings.Clock=true; Refresh(); Reflow(); };
            Find<CheckBox>("VerseSwitch").Click+=delegate { Settings.Verse=!Settings.Verse; Refresh(); };
            Find<CheckBox>("Eco").Click+=delegate { Settings.Eco=!Settings.Eco; Refresh(); };
            Find<CheckBox>("South").Click+=delegate {
                Settings.South=Find<CheckBox>("South").IsChecked==true;
                if(Year.Display==Mode.Calendar) Year.Select(Almanac.Today(minute,Settings.South),Mode.Calendar);
                ApplyScene();
            };
            var languages=Find<ComboBox>("Languages");
            languages.Items.Add(T("随系统"));
            foreach(var name in Lang.Names) languages.Items.Add(name);
            languages.SelectedIndex=settings.Language+1;
            languages.SelectionChanged+=delegate {
                if(LanguageChosen!=null && languages.SelectedIndex-1!=Settings.Language)
                    LanguageChosen(languages.SelectedIndex-1);
            };
            AddModes(true,new[]{"跟随","清晨","白昼","黄昏","夜晚"});
            AddModes(false,new[]{"自动","晴朗","细雨","薄雾","飘雪"});
            var cats=Find<UniformGrid>("CatModes");
            foreach(string name in new[]{"隐藏","静坐","悠闲","活泼"})
            {
                int value=cats.Children.Count;
                var choice=new Button{Content=T(name),FontSize=12.5,Height=28};
                choice.Click+=delegate { Settings.Cat=value; Refresh(); };
                cats.Children.Add(choice);
            }
            Button("Dismiss").Click+=delegate { Open(false); };
            Button("Audio").Click+=delegate { ToggleSound(); };
            clock.Click+=delegate { Settings.Clock=clock.IsChecked==true; Refresh(); };
            motion.Click+=delegate { Settings.Motion=motion.IsChecked==true; Refresh(); };
            pin.Click+=delegate { Settings.Pin=pin.IsChecked==true; Refresh(); };
            sound.Click+=delegate { ToggleSound(); };
            level.ValueChanged+=delegate {
                if(updating) return;
                Settings.Volume=(int)level.Value;
                Settings.Sound=Settings.Volume>0;
                Refresh();
            };
            foreach(string name in new[]{ "Auto","Play","Audio","Config","Full","Quit","Minimize","Mini","Dismiss","Songs","Calendar","Wallpaper" })
                AutomationProperties.SetName(Button(name),Button(name).ToolTip.ToString());
            Root.SizeChanged+=delegate { Reflow(); };
            Year.Select(settings.Display==Mode.Calendar?Almanac.Today(now,settings.South):settings.Picture,settings.Display);
            UpdateClock(now);
            ApplyScene();
        }

        void UpdatePin()
        {
            Month.PinButton.Background=Settings.WallCalendar?Brushwork.Ink("9BD4BD"):Brushes.Transparent;
            Month.PinButton.ToolTip=Settings.WallCalendar?
                Lang.Pick("取消固定月历","取消固定月曆","Unpin calendar","暦の固定を解除","달력 고정 해제","Desanclar calendario"):
                Lang.Pick("固定到壁纸 · 可拖动月份","固定到桌布 · 可拖曳月份","Pin to wallpaper · Drag the month to move","壁紙に固定・月をドラッグで移動","배경에 고정 · 월을 끌어서 이동","Fijar al fondo · Arrastra el mes para mover");
            AutomationProperties.SetName(Month.PinButton,(string)Month.PinButton.ToolTip);
        }

        void SetMonthPosition(double x,double y)
        {
            double scale=flyout.LayoutTransform.Value.M11;
            double width=Math.Max(1,Root.ActualWidth-354*scale), height=Math.Max(1,Root.ActualHeight-430*scale);
            Settings.MonthX=(int)Math.Max(0,Math.Min(1000,1000*x/width));
            Settings.MonthY=(int)Math.Max(0,Math.Min(1000,1000*y/height));
            Reflow();
        }

        void AddModes(bool light,string[] names)
        {
            var parent=Find<UniformGrid>(light?"LightModes":"WeatherModes");
            for(int i=0;i<names.Length;i++)
            {
                int value=i;
                var b=new Button{Content=T(names[i]),FontSize=Lang.Id==5?11:12.5,Height=30};
                b.Click+=delegate {
                    if(light) Settings.Light=value; else Settings.Weather=value;
                    Refresh();
                };
                parent.Children.Add(b);
            }
        }

        void MarkModes(string grid,int value)
        {
            var items=Find<UniformGrid>(grid).Children;
            for(int i=0;i<items.Count;i++)
            {
                var b=(Button)items[i];
                b.Foreground=i==value?Brushes.White:ink;
                b.Background=i==value?green:Brushes.Transparent;
            }
        }

        internal void ShowMonth()
        {
            if(background) return;
            bool was=flyout.Children.Contains(Month);
            Open(false);
            if(was) return;
            Month.Reset(minute);
            Panel(Month);
        }

        internal void ShowPlayer()
        {
            if(background) return;
            bool was=flyout.Children.Contains(Player);
            Open(false);
            if(!was) Panel(Player);
        }

        void Panel(Grid panel)
        {
            flyout.Children.Add(panel);
            flyout.Visibility=Visibility.Visible;
            Button(panel==Month?"Calendar":"Songs").Background=Brushwork.Ink("DCEDE7");
            Reveal(true); Reflow();
        }

        void Preview(DateTime date)
        {
            preview=date;
            Paint(Almanac.Today(date,Settings.South));
            Lighting();
        }

        internal void Mirror(LakeView model)
        {
            var s=model.Settings;
            Settings.Motion=s.Motion; Settings.Verse=s.Verse; Settings.Clock=s.Clock; Settings.Eco=s.Eco;
            Settings.WallCalendar=s.WallCalendar; Settings.MonthX=s.MonthX; Settings.MonthY=s.MonthY;
            Settings.South=s.South;
            Settings.Cat=s.Cat;
            Settings.ClockX=s.ClockX; Settings.ClockY=s.ClockY; Settings.Light=s.Light; Settings.Weather=s.Weather;
            Year.Select(model.Year.Current,Mode.Manual);
            ApplyScene(); Reflow();
        }

        internal void Open(bool show)
        {
            if(background) return;
            flyout.Visibility=Visibility.Collapsed;
            flyout.Children.Clear();
            Button("Calendar").Background=Brushes.Transparent;
            Button("Songs").Background=Player.Playing?Brushwork.Ink("CDECDC"):Brushes.Transparent;
            if(preview.HasValue) { preview=null; Paint(Year.Current); Lighting(); }
            options.Visibility=show?Visibility.Visible:Visibility.Collapsed;
            Button("Config").Background=show?Brushwork.Ink("DCEDE7"):Brushes.Transparent;
            if(show) Reveal(true);
            Reflow();
        }

        internal void Reveal(bool show)
        {
            if(background) return;
            chrome.Visibility=show?Visibility.Visible:Visibility.Hidden;
        }

        internal void WindowMode(bool small,bool fullscreen)
        {
            mini=small; full=fullscreen;
            Button("Mini").ToolTip=T(mini?"恢复窗口 (P)":"置顶小窗 (P)");
            Button("Mini").Background=mini?Brushwork.Ink("CEE7DC"):Brushes.Transparent;
            Button("Full").ToolTip=T(full?"退出全屏 (Esc)":"全屏赏景 (F11)");
            Find<Path>("FullIcon").Data=Brushwork.Shape(full?
                "M3,9 H8 V4 M16,4 V9 H21 M21,15 H16 V20 M8,20 V15 H3":
                "M3,9 V4 H8 M16,4 H21 V9 M21,15 V20 H16 M8,20 H3 V15");
            pin.IsEnabled=!mini;
            pin.Opacity=mini?.56:1;
            pin.IsChecked=mini||Settings.Pin;
            Open(false);
            Reveal(true);
            Reflow();
        }

        static void Place(FrameworkElement node,double scale,Thickness margin)
        {
            node.LayoutTransform=new ScaleTransform(scale,scale);
            node.Margin=margin;
        }

        internal void ShiftClock(Point origin,Vector delta)
        {
            double x=Root.ActualWidth-poem.ActualWidth*poem.LayoutTransform.Value.M11;
            double y=Root.ActualHeight-poem.ActualHeight*poem.LayoutTransform.Value.M22;
            Settings.ClockX=(int)Math.Max(0,Math.Min(1000,1000*(origin.X+delta.X)/Math.Max(x,1)));
            Settings.ClockY=(int)Math.Max(0,Math.Min(1000,1000*(origin.Y+delta.Y)/Math.Max(y,1)));
            Reflow();
        }

        void Reflow()
        {
            double w=Root.ActualWidth,h=Root.ActualHeight;
            if(w<100 || h<100) return;
            double scale=Math.Min(w/1280,h/720);
            double ux=Math.Min(1.45,Math.Max(.85,scale));
            bool western=Lang.Id==2 || Lang.Id==5;
            bool compact=w<720 || h<410;
            foreach(var b in Buttons)
            {
                b.Width=compact?46:(western?104:92);
                ((StackPanel)b.Content).Children[1].Visibility=compact?Visibility.Collapsed:Visibility.Visible;
            }
            play.Width=auto.Width=western?103:94;
            play.FontSize=auto.FontSize=western?14:16;
            double controls=Math.Min(ux,Math.Min((w-20)/(compact?566:western?930:832),h/(compact?350:480)));
            var box=Find<Viewbox>("Stage");
            // Crop more sky than shore on ultrawide displays, so the dock clears the cat.
            double visibleWidth=Math.Min(w,h*2.62),visibleHeight=Math.Min(h,w/1.24);
            double left=(w-visibleWidth)/2,top=(h-visibleHeight)/2;
            double dx=Math.Max(0,visibleHeight*1.51-visibleWidth);
            double dy=Math.Max(0,visibleWidth/1.915-visibleHeight);
            box.Width=visibleWidth+dx;
            box.Height=visibleHeight+dy;
            box.Margin=new Thickness(left-dx*.36,top-dy*.70,left-dx*.64,top-dy*.30);
            double type=Math.Min(visibleWidth/1280,visibleHeight/690);
            if(compact) type*=1.1;
            double px=Settings.ClockX<0?left+visibleWidth*.181-type*200:(w-400*type)*Settings.ClockX/1000;
            double py=Settings.ClockY<0?top+visibleHeight*(compact?.13:.175):(h-222*type)*Settings.ClockY/1000;
            Place(poem,type,new Thickness(px,py,0,0));
            if(background)
            {
                Month.Visibility=Settings.WallCalendar?Visibility.Visible:Visibility.Collapsed;
                double size=Math.Min(1.16,Math.Min(h/645,w/425));
                double xRoom=w-354*size, yRoom=h-430*size;
                Place(Month,size,new Thickness(xRoom*(Settings.MonthX<0?.963:Settings.MonthX/1000.0),
                    Math.Min(yRoom-h*.08,yRoom*(Settings.MonthY<0?.11:Settings.MonthY/1000.0)),0,0));
                return;
            }
            double tools=Math.Min((w-20)/(compact?487:western?706:622),compact?Math.Min(.78,h/390):ux);
            Button("Wallpaper").Width=compact?52:western?164:136;
            Button("Calendar").Width=Button("Songs").Width=compact?42:western?104:86;
            if(western && !compact) Button("Calendar").Width=Lang.Id==5?130:118;
            if(Lang.Id==3 && !compact) play.Width=112;
            foreach(string label in new[]{"DeskText","CalendarLabel","SongsLabel"})
                Find<TextBlock>(label).Visibility=compact?Visibility.Collapsed:Visibility.Visible;
            Place(Find<Grid>("Toolbar"),tools,new Thickness(0,Math.Min(23*tools,h*.038),26*tools,0));
            double topGap=tools*69+10;
            double cardScale=Math.Min(ux,Math.Min((w-42)/356,(h-topGap-14)/470));
            Place(options,cardScale,new Thickness(0,topGap,26*tools,0));
            var where=new Thickness(0,topGap,26*tools,0);
            bool movable=flyout.Children.Contains(Month);
            flyout.HorizontalAlignment=movable?HorizontalAlignment.Left:HorizontalAlignment.Right;
            if(movable)
                where=new Thickness(Settings.MonthX<0?w-354*cardScale-26*tools:(w-354*cardScale)*Settings.MonthX/1000,
                    Settings.MonthY<0?topGap:(h-430*cardScale)*Settings.MonthY/1000,0,0);
            Place(flyout,cardScale,where);
            Find<Grid>("Bar").Visibility=(compact || where.Top+470*cardScale+106*controls>h) && Popup?Visibility.Hidden:Visibility.Visible;
            Place(Find<Grid>("Bar"),controls,new Thickness(0,0,0,(compact?20:32)*controls));
        }

        internal void ToggleSound()
        {
            Settings.Sound=!Settings.Sound;
            if(Settings.Sound && Settings.Volume==0) Settings.Volume=24;
            Refresh();
        }

        internal void Refresh()
        {
            updating=true;
            clock.IsChecked=Settings.Clock;
            motion.IsChecked=Settings.Motion;
            sound.IsChecked=Settings.Sound;
            Find<CheckBox>("VerseSwitch").IsChecked=Settings.Verse;
            Find<CheckBox>("Eco").IsChecked=Settings.Eco;
            Find<CheckBox>("South").IsChecked=Settings.South;
            Find<StackPanel>("VerseRow").Visibility=Settings.Verse?Visibility.Visible:Visibility.Hidden;
            MarkModes("LightModes",Settings.Light);
            MarkModes("WeatherModes",Settings.Weather);
            MarkModes("CatModes",Settings.Cat);
            Lighting();
            pin.IsChecked=mini||Settings.Pin;
            level.Value=Settings.Volume;
            Find<TextBlock>("Percent").Text=Settings.Volume+" %";
            Find<Path>("Wave").Data=Brushwork.Shape(Settings.Sound?
                "M16,9 Q19,12 16,15 M19,6 Q25,12 19,18":"M16,9 L22,15 M22,9 L16,15");
            Button("Audio").ToolTip=T(Settings.Sound?"关闭环境音":"开启环境音")+" · "+T(sounds[(int)Year.Current])+" (M)";
            sound.Content=T("环境音")+" · "+T(sounds[(int)Year.Current]);
            AutomationProperties.SetName(Button("Audio"),Button("Audio").ToolTip.ToString());
            poem.Visibility=Settings.Clock?Visibility.Visible:Visibility.Hidden;
            Air.Visibility=Settings.Motion?Visibility.Visible:Visibility.Hidden;
            if(!Settings.Motion && Fading) FinishTransition();
            if(shown.HasValue) Cat.Set(shown.Value,Settings.Cat);
            updating=false;
            if(Changed!=null) Changed();
        }

        internal void Select(Scene s,Mode m)
        {
            Year.Select(s,m);
            ApplyScene();
            Open(false);
        }

        internal void Step(int dir) { Open(false); Year.Move(dir); ApplyScene(); }
        internal void Tour() { Select(Year.Current,Year.Display==Mode.Tour?Mode.Manual:Mode.Tour); }
        internal void Automatic(DateTime d) { Select(Almanac.Today(d,Settings.South),Mode.Calendar); }

        internal void Tick(DateTime now,double delta,bool draw=true)
        {
            if(!preview.HasValue)
            {
                Year.Tick(now,delta,Settings.South);
                if(Year.Current!=shown || Year.Display!=mode) ApplyScene();
            }
            UpdateClock(now);
            if(Settings.Motion && draw)
            {
                seconds+=delta;
                Air.Time=seconds;
                Air.InvalidateVisual();
            }
            if(draw) Cat.Advance(delta);
            if(Fading)
            {
                transition+=delta;
                double f=Math.Min(1,transition/(Year.Display==Mode.Tour ? 1.75 : .91));
                next.Opacity=f*f*(3-2*f);
                if(f>=1) FinishTransition();
            }
            if(draw && Year.Display==Mode.Tour && Math.Abs(Year.Elapsed-lastRing)>.1)
            {
                double a=Year.Elapsed/Almanac.Interval*Math.PI*2;
                var figure=new PathFigure {StartPoint=new Point(12,2)};
                figure.Segments.Add(new ArcSegment(new Point(12+10*Math.Sin(a),12-10*Math.Cos(a)),
                    new Size(10,10),0,a>Math.PI,SweepDirection.Clockwise,true));
                progress.Data=new PathGeometry(new[]{figure});
                lastRing=Year.Elapsed;
            }
        }

        DateTime minute;
        void UpdateClock(DateTime now)
        {
            if(lastTime!=null && minute.Date==now.Date && minute.Hour==now.Hour && minute.Minute==now.Minute) return;
            if(minute.Date!=now.Date && (background || flyout.Children.Contains(Month)))
            {
                Month.Reset(now);
                if(preview.HasValue) {preview=null; Paint(Year.Current);}
            }
            minute=now;
            lastTime=now.ToString("HH:mm",CultureInfo.InvariantCulture);
            Find<TextBlock>("Time").Text=lastTime;
            Find<TextBlock>("Date").Text=now.ToString(Lang.Pick("M 月 d 日","M 月 d 日","MMM d","M月d日","M월 d일","d MMM"),Lang.Culture);
            Find<TextBlock>("Day").Text=now.ToString("dddd",Lang.Culture);
            string lunar=MonthPanel.LocalTerm(now);
            Find<TextBlock>("Lunar").Text=Lang.Chinese?(lunar.Length>0?lunar:MonthPanel.LunarLabel(now)):now.Year.ToString();
            if(shown.HasValue) Lighting();
        }

        void Lighting()
        {
            if(!shown.HasValue) return;
            sky.Set(preview.HasValue?preview.Value.Date+minute.TimeOfDay:minute,shown.Value,Settings,Air);
            bool dark=sky.Night>.61 || (Settings.ClockX>320 || Settings.ClockY>510);
            TextElement.SetForeground(poem,dark?Brushes.FloralWhite:tones[(int)shown.Value]);
            if(dark && poem.Effect==null) poem.Effect=new System.Windows.Media.Effects.DropShadowEffect{
                Color=Color.FromRgb(16,32,58),Opacity=.88,BlurRadius=7,ShadowDepth=1};
            if(!dark) poem.Effect=null;
        }

        void FinishTransition()
        {
            still.Source=next.Source;
            next.Source=null;
            next.Opacity=0;
            if(shown.HasValue) Cat.Set(shown.Value,Settings.Cat);
        }

        void Paint(Scene current)
        {
            int index=(int)current;
            if(current!=shown)
            {
                if(Fading && next.Opacity>.5) FinishTransition();
                next.Source=Shore.SceneArt(current);
                transition=0;
                next.Opacity=0;
                bool instant=!shown.HasValue || !Settings.Motion || still.Source==next.Source;
                Air.Picture=current;
                var seal=Find<TextBlock>("Seal");
                seal.Text=Almanac.Seals[index];
                var badge=(Border)seal.Parent;
                var verse=Find<TextBlock>("Verse");
                verse.Text=T(Almanac.Verses[index]);
                if(!Lang.Chinese)
                {
                    badge.Visibility=Visibility.Collapsed;
                    verse.FontFamily=new FontFamily("Georgia, Yu Mincho, Malgun Gothic, Microsoft YaHei UI");
                    verse.FontSize=18;
                    verse.FontStyle=(Lang.Id==2 || Lang.Id==5)?FontStyles.Italic:FontStyles.Normal;
                }
                shown=current;
                Cat.Set(current,Settings.Cat);
                if(instant) FinishTransition();
            }
        }

        void ApplyScene()
        {
            Scene current=Year.Current;
            int index=(int)current;
            Paint(current);
            Settings.Display=Year.Display;
            Settings.Picture=current;
            mode=Year.Display;
            bool calendar=mode==Mode.Calendar, touring=mode==Mode.Tour;
            auto.Background=calendar?green:Brushes.Transparent;
            auto.Foreground=calendar?Brushes.White:ink;
            play.Background=touring?Brushwork.Ink("D9F0E7"):Brushes.Transparent;
            for(int i=0;i<Buttons.Length;i++)
            {
                Buttons[i].Background=i==index?Brushwork.Tints[i]:Brushes.Transparent;
                Buttons[i].Foreground=i==index?Brushwork.Accents[i]:ink;
                Buttons[i].FontWeight=i==index?FontWeights.SemiBold:FontWeights.Normal;
            }
            Find<TextBlock>("PlayText").Text=T(touring?"暂停":"轮播");
            play.ToolTip=T(touring?"停留在当前场景 (空格)":"一分钟轮播四季 (空格)");
            AutomationProperties.SetName(play,play.ToolTip.ToString());
            Find<Path>("Transport").Data=Brushwork.Shape(touring?"M8,6 H11 V18 H8Z M14,6 H17 V18 H14Z":"M6,4 Q6,2 8,3 L21,11 Q23,12 21,13 L8,21 Q6,22 6,20Z");
            progress.Data=null;
            lastRing=-1;
            Refresh();
        }
    }
}
