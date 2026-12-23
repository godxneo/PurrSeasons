using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
using System.Collections.Generic;

namespace Lakeside
{
    internal static class Checks
    {
        static int passed;
        static long Signature(BitmapSource source)
        {
            int stride=source.PixelWidth*4;
            var pixels=new byte[stride*source.PixelHeight];
            source.CopyPixels(pixels,stride,0);
            long val=0;
            for(int i=0;i<pixels.Length;i+=4) val+=pixels[i]*3+pixels[i+1]*5+pixels[i+2]*7;
            return val;
        }
        static void Check(bool ok,string message)
        {
            if(!ok) throw new Exception(message);
            passed++;
        }

        static void Save(BitmapSource bmp,string name)
        {
            using(var file=File.Create("build/"+name+".png"))
            {
                var e=new PngBitmapEncoder();
                e.Frames.Add(BitmapFrame.Create(bmp));
                e.Save(file);
            }
        }

        internal static RenderTargetBitmap Draw(LakeView v,int w,int h,string name)
        {
            v.Root.Measure(new Size(w,h));
            v.Root.Arrange(new Rect(0,0,w,h));
            v.Root.UpdateLayout();
            var bmp=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
            bmp.Render(v.Root);
            if(name!=null) Save(bmp,name);
            return bmp;
        }

        static void Rules()
        {
            var calendar=new Almanac();
            const string months="550112223345";
            for(int i=1;i<=12;i++)
            {
                var date=new DateTime(2028,i,DateTime.DaysInMonth(2028,i));
                calendar.Tick(date,1);
                Check((int)calendar.Current==months[i-1]-'0',"month "+i);
                calendar.Tick(date.AddDays(1),1);
                Check((int)calendar.Current==months[i%12]-'0',"rollover "+i);
                calendar.Tick(date,1,true);
                Check((int)calendar.Current==months[(i+5)%12]-'0',"southern month "+i);
            }
            calendar.Select(Scene.Cicada,Mode.Manual);
            calendar.Tick(new DateTime(2026,12,21),60);
            Check(calendar.Current==Scene.Cicada,"manual lock");
            calendar.Select(Scene.Snow,Mode.Tour);
            for(int i=0;i<6;i++)
            {
                calendar.Tick(DateTime.Today,10);
                Check((int)calendar.Current==i,"tour order");
            }
            calendar.Move(1);
            Check(calendar.Current==Scene.Bud && calendar.Display==Mode.Manual,"forward");
            calendar.Move(-1);
            Check(calendar.Current==Scene.Snow,"back");
            var pref=new Preferences{ Volume=62, Picture=Scene.Cicada, Clock=false, Display=Mode.Manual, Pin=true, South=true };
            string path=Path.GetFullPath("build/test.ini");
            pref.Save(path);
            var actual=Preferences.Read(path);
            Check(actual.Volume==62 && !actual.Clock && !actual.Sound && actual.Motion && actual.Pin &&
                actual.Picture==Scene.Cicada && actual.Display==Mode.Manual && actual.South,"settings");
            File.WriteAllText(path,"volume=110\nmode=-1\npicture=5678\nclock=?");
            actual=Preferences.Read(path);
            Check(actual.Display==Mode.Calendar && actual.Volume==100 && actual.Clock && (int)actual.Picture==0,"bounds");
            File.WriteAllText(path,"motion=0");
            Check(Preferences.Read(path).Wind==0,"legacy reduced motion");
            File.WriteAllText(path,"motion=0\nwind=3");
            Check(Preferences.Read(path).Wind==3,"independent wind");
            Console.WriteLine("Calendar, tour, preferences OK");
        }

        static void Audio()
        {
            var gen=new Field();
            var unique=new HashSet<long>();
            for(int i=0;i<6;i++)
            {
                var data=new short[Field.Rate*8];
                gen.Fill(data,(Scene)i,100);
                long power=0; int peak=0;
                foreach(short s in data)
                {
                    peak=Math.Max(peak,Math.Abs((int)s));
                    power+=s*s;
                }
                unique.Add(power);
                double rms=Math.Sqrt((double)power/data.Length);
                Console.WriteLine("{0}: peak {1}, RMS {2:F1}",Almanac.Art[i],peak,rms);
                Check(peak<32760 && rms>50 && rms<1200,"gain");
                Check(Array.FindAll(data,s=>s==0).Length>data.Length/4,"quiet intervals");
                var mute=new short[Field.Rate/2];
                gen.Fill(mute,(Scene)i,0);
                Check(mute[mute.Length-1]==0,"mute");
            }
            Check(unique.Count>=4,"sound variation");
        }

        static void Render()
        {
            var dt=new DateTime(2026,12,21,16,28,0);
            var v=new LakeView(new Preferences(),dt);
            var previews=new List<BitmapSource>();
            for(int i=0;i<6;i++)
            {
                dt=new DateTime(2026,new[]{3,4,7,10,11,12}[i],18,16,28,0);
                v.Automatic(dt);
                v.Tick(dt,1.1);
                Check((int)v.Year.Current==i && !v.Fading,"current scene");
                Check(v.Find<Image>("Still").Source.Width>1000,"resource");
                var bmp=Draw(v,1280,720,Almanac.Art[i]);
                previews.Add(bmp);
                Check(v.Find<Grid>("Bar").ActualWidth>750,"bar");
                Check(v.Buttons[i].Background==Brushwork.Tints[i],"badge");
            }
            var group=new DrawingVisual();
            using(var dc=group.RenderOpen())
            {
                for(int i=0;i<6;i++)
                    dc.DrawImage(previews[i],new Rect((i%2)*726,(i/2)*411,720,405));
            }
            var all=new RenderTargetBitmap(1446,1227,96,96,PixelFormats.Pbgra32);
            all.Render(group);
            Save(all,"seasons");
            v.Select(Scene.Blossom,Mode.Manual);
            v.Tick(dt,.42);
            Check(v.Fading,"transition");
            v.Select(Scene.Bare,Mode.Manual);
            v.Tick(dt,1.2);
            Check(!v.Fading && v.Air.Picture==Scene.Bare,"interrupt");
            v.Buttons[1].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            v.Tick(dt,1.1);
            Check(v.Year.Current==Scene.Blossom,"scene button");
            v.Button("Play").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            v.Tick(dt,4.1);
            v.Open(true);
            v.ToggleSound();
            Draw(v,1024,576,"options");
            Check(v.Popup && v.Settings.Sound && v.Year.Display==Mode.Tour,"options");
            v.Open(false);
            v.WindowMode(true,false);
            Draw(v,486,273,"mini-controls");
            v.Open(true);
            Draw(v,486,273,"mini-options");
            Check(v.Find<Grid>("Bar").Visibility==Visibility.Hidden,"compact popup");
            v.Open(false);
            Check(v.Find<Grid>("Bar").Visibility==Visibility.Visible,"compact controls");
            v.Reveal(false);
            Draw(v,486,273,"mini");
            v.WindowMode(false,false);
            v.ToggleSound();
            v.Settings.Motion=false;
            v.Settings.Clock=false;
            v.Refresh();
            v.Step(1);
            Check(!v.Fading && v.Air.Visibility==Visibility.Hidden && !v.Settings.Sound,"static");
            v.Settings.Motion=true;
            v.Settings.Clock=true;
            v.Refresh();
            v.Automatic(dt);
            v.Tick(dt,1.1);
            v.WindowMode(false,true);
            Draw(v,1433,600,"ultrawide");
            var lake=v.Find<Grid>("Lake");
            Point cat=lake.TranslatePoint(new Point(875,593),v.Root);
            Point tray=v.Find<Grid>("Bar").TranslatePoint(new Point(),v.Root);
            Check(cat.Y>0 && cat.Y<tray.Y && cat.X<1433,"wide framing");
            Check(lake.TranslatePoint(new Point(),v.Root).X<1,"wide fill");
            Draw(v,800,600,"narrow");
            Check(lake.TranslatePoint(new Point(1280,720),v.Root).Y>=599,"narrow fill");
            for(int i=0;i<6;i++)
            {
                v.Select((Scene)i,Mode.Manual);
                v.Tick(dt,1.5);
                long first=Signature(Draw(v,640,360,null));
                v.Tick(dt,.3);
                Check(first!=Signature(Draw(v,640,360,null)),"moving pixels "+i);
            }
            foreach(Point touch in new[]{new Point(873,550),new Point(226,568),new Point(809,200)})
            {
                v.Tick(dt,4);
                long before=Signature(Draw(v,640,360,null));
                v.Air.Touch(touch);
                v.Air.Time+=.53;
                v.Air.InvalidateVisual();
                var withEffect=Signature(Draw(v,640,360,null));
                v.Air.Touch(new Point(-400,-400));
                v.Air.InvalidateVisual();
                var withoutEffect=Signature(Draw(v,640,360,null));
                Check(before!=withEffect && withoutEffect!=withEffect,"touch "+touch);
            }
            v.Tick(new DateTime(2027,2,3,0,1,0),.1);
            Check(v.Find<TextBlock>("Time").Text=="00:01","clock");
            Console.WriteLine("WPF scene rendering OK");
        }

        static void Editions()
        {
            Check(Lang.Detect(System.Globalization.CultureInfo.GetCultureInfo("zh-HK"))==1,"HK");
            Check(Lang.Detect(System.Globalization.CultureInfo.GetCultureInfo("es-MX"))==5,"ES");
            Check(Lang.Detect(System.Globalization.CultureInfo.GetCultureInfo("pt-BR"))==2,"fallback");
            int[] months={4,11,12,3,8,10};
            int[] hours={10,18,22,7,16,17};
            var sheet=new DrawingVisual();
            using(var context=sheet.RenderOpen())
            for(int i=0;i<6;i++)
            {
                Lang.Use(i);
                var date=new DateTime(2026,months[i],21,hours[i],46,0);
                var view=new LakeView(new Preferences{Language=i},date);
                var south=view.Find<CheckBox>("South");
                south.IsChecked=true;
                south.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
                Check(view.Year.Current==Almanac.Today(date,true) && view.Month.Selected==date.Date,"hemisphere switch "+i);
                south.IsChecked=false;
                south.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
                Check(view.Year.Current==Almanac.Today(date) && !view.Settings.South,"hemisphere restore "+i);
                view.Tick(date,2.1);
                Check(view.Find<TextBlock>("DeskText").Text==Words.T("设为壁纸"),"localized shell "+i);
                Check(view.Find<TextBlock>("Lunar").Text.Length>0,"local date "+i);
                view.ShowMonth();
                Check(view.Popup && view.Month.Selected==date.Date,"open calendar "+i);
                Draw(view,1280,720,"month-"+i);
                view.Month.PinButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Check(view.Settings.WallCalendar,"calendar pin");
                var wall=new LakeView(view.Settings.Copy(),date,true);
                wall.Mirror(view);
                wall.Tick(date,.35);
                Draw(wall,1280,720,i==0?"calendar-wall":null);
                Check(wall.Month.Visibility==Visibility.Visible && !wall.Root.IsHitTestVisible,"calendar under icons");
                view.Month.PinButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                wall.Mirror(view);
                Check(wall.Month.Visibility==Visibility.Collapsed,"calendar unpin");
                if(i==2)
                {
                    view.Open(false); view.Reveal(false);
                    Draw(view,1433,600,"night");
                    view.Reveal(true);
                }
                view.ShowPlayer();
                Check(view.Popup && view.Player.Count==0 && !view.Player.Playing,"quiet player "+i);
                Draw(view,1088,612,"player-"+i);
                view.Open(true);
                Draw(view,1088,612,"options-"+i);
                view.Open(false);
                if(i%3==0) view.ShowMonth();
                else if(i%3==1) view.ShowPlayer();
                else view.Open(true);
                var frame=Draw(view,1088,612,null);
                context.DrawImage(frame,new Rect((i%2)*729,(i/2)*414,720,405));
                view.Open(false);
                view.ShiftClock(new Point(),new Vector(1200,2000));
                Check(view.Settings.ClockX==1000 && view.Settings.ClockY==1000,"drag limits");
                view.Button("ResetClock").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Check(view.Settings.ClockX==-1 && view.Settings.ClockY==-1,"restore clock");
                view.Player.Dispose();
            }
            var group=new RenderTargetBitmap(1449,1233,96,96,PixelFormats.Pbgra32);
            group.Render(sheet);
            Save(group,"languages");
            Lang.Use(0);
            Check(Atmosphere.Weather(new DateTime(2026,4,5),Scene.Blossom,0)==2,"Qingming rain");
            Check(Atmosphere.Weather(new DateTime(2026,9,7),Scene.Maple,0)==3,"Bailu mist");
            Check(Atmosphere.Weather(new DateTime(2026,12,7),Scene.Snow,1)==1,"winter clear override");
            Console.WriteLine("Localized panels and weather OK");
        }

        static void WindowChecks()
        {
            using(var quiet=new Soundscape())
            {
                var play=typeof(Soundscape).GetMethod("Play",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
                Console.WriteLine("Silent waveOut device test: "+play.Invoke(quiet,null));
            }
            var app=new Application();
            var win=new LakeWindow(null) { Opacity=0, ShowInTaskbar=false, ShowActivated=false };
            int state=0;
            var timer=new System.Windows.Threading.DispatcherTimer { Interval=TimeSpan.FromMilliseconds(250) };
            double width=0;
            var v=win.View;
            timer.Tick+=delegate {
                Console.WriteLine("State {0} {1}x{2} animation={3:F2} tour={4:F2}",
                    state,win.ActualWidth,win.ActualHeight,v.Air.Time,v.Year.Elapsed);
                switch(state++)
                {
                    case 0:
                        width=win.ActualWidth;
                        Check(width>0 && v.Air.Time>0,"running");
                        v.Button("Mini").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        break;
                    case 1:
                        Check(win.Mini && win.Topmost && win.ActualWidth<=500,"mini");
                        v.Button("Full").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        break;
                    case 2:
                        Check(win.Full && !win.Mini && win.ActualWidth>500,"full");
                        v.Button("Full").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        break;
                    case 3:
                        Check(!win.Full && !win.Mini && Math.Abs(width-win.ActualWidth)<2,"restore");
                        v.Button("Minimize").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        break;
                    case 4:
                        Check(win.WindowState==WindowState.Minimized,"minimize");
                        win.WindowState=WindowState.Normal;
                        v.Button("Play").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        break;
                    case 5:
                        Check(win.WindowState==WindowState.Normal && v.Year.Elapsed>0,"resume");
                        timer.Stop();
                        string[] titles={"猫见四季","貓見四季","PurrSeasons","PurrSeasons","PurrSeasons","PurrSeasons"};
                        for(int language=0;language<titles.Length;language++)
                        {
                            win.ChangeLanguage(language);
                            Check(win.Title==titles[language],"window title "+language);
                        }
                        win.View.Button("Quit").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        break;
                }
            };
            win.ContentRendered+=delegate { timer.Start(); };
            app.Run(win);
            Check(state==6,"window closed");
            Console.WriteLine("Window events OK");
        }

        static void CatTest()
        {
            Lang.Use(0);
            var dt=new DateTime(2026,10,4,14,0,0);
            var path="build/companion-settings.ini";
            new Preferences{Cat=3,Motion=false}.Save(Path.GetFullPath(path));
            Check(Preferences.Read(path).Cat==3,"save cat");
            File.WriteAllText(path,"motion=0\nwind=3");
            Check(Preferences.Read(path).Cat==1,"legacy motion preference");
            for(int i=0;i<6;i++)
            {
                var p=new Preferences{Motion=false,Clock=false,Light=2,Weather=1,Cat=3,Display=Mode.Manual,Picture=(Scene)i};
                var v=new LakeView(p,dt);
                v.Reveal(false);
                var start=Draw(v,1280,720,null);
                var origin=v.Cat.Center;
                Check(v.Cat.Touch(origin),"first touch");
                v.Tick(dt,6.5);
                var end=Draw(v,1280,720,"cat-"+i);
                Check(v.Cat.Center.X<origin.X-180 && v.Cat.Index==156,"walk");
                Check(v.Cat.Touch(v.Cat.Center) && !v.Cat.Touch(origin),"moving touch");
                var tree=new Int32Rect(580,40,690,340);
                Check(Signature(new CroppedBitmap(start,tree))==Signature(new CroppedBitmap(end,tree)),"static canopy");
                var wall=new LakeView(new Preferences(),dt,true);
                wall.Mirror(v);
                Check(wall.Cat.Mode==3 && wall.Cat.Season==(Scene)i,"wallpaper companion");
                v.Tick(dt,18.5);
                Check(v.Cat.Index==0 && v.Cat.Center==origin,"walk back");
                if(i==3){
                    var poses=new DrawingVisual();
                    using(var dc=poses.RenderOpen()){
                        double last=0;
                        int j=0;
                        foreach(double sec in new double[]{14.9,15.9,16.23,16.56,17.1,18.2,19.1,19.8,20.5,21.2,21.8,22.5,23.46,23.9,24.4,24.98}){
                            v.Tick(dt,sec-last);last=sec;
                            var point=v.Cat.Center;
                            var crop=new CroppedBitmap(Draw(v,1671,941,null),
                                new Int32Rect((int)(point.X*1671/1280)-136, (int)(point.Y*941/720)-92,286,180));
                            dc.DrawImage(crop,new Rect((j%4)*286,(j/4)*180,286,180));
                            j++;
                        }
                    }
                    var sample=new RenderTargetBitmap(1144,720,96,96,PixelFormats.Pbgra32);
                    sample.Render(poses);Save(sample,"return");
                }
                var controls=v.Find<System.Windows.Controls.Primitives.UniformGrid>("CatModes");
                for(int mode=0;mode<=3;mode++){
                    ((Button)controls.Children[mode]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    v.Tick(dt,1.2);
                    Check(v.Settings.Cat==mode && v.Cat.Mode==mode && (v.Cat.Index>0)==(mode>=2),"companion modes");
                    if(mode==0)Draw(v,1280,720,"shore-"+i);
                }
                v.Player.Dispose();
            }
        }

        static void DesktopCheck()
        {
            var app=new Application();
            var w=new LakeWindow(null) { Opacity=0, ShowInTaskbar=false, ShowActivated=false };
            var timer=new System.Windows.Threading.DispatcherTimer { Interval=TimeSpan.FromMilliseconds(800) };
            int step=0;
            bool gone=false;
            string problem=null;
            w.ContentRendered+=delegate { if(step==0) timer.Start(); };
            timer.Tick+=delegate {
                try
                {
                    switch(step++)
                    {
                        case 0:
                            w.View.Button("Wallpaper").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                            Check(w.deskLayer!=null && !w.IsVisible,"start desktop "+w.DesktopError);
                            Console.WriteLine(w.deskLayer.Layout);
                            break;
                        case 1:
                            Check(w.deskLayer.Inspect(),"surface order, bounds, visibility");
                            Check(w.deskLayer.AllRendered(),"WPF renderer");
                            w.ReturnToWindow();
                            w.View.Step(1);
                            w.View.ShowMonth();
                            w.View.Month.PinButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                            Check(w.View.Settings.WallCalendar,"pinned calendar");
                            break;
                        case 2:
                            Check(w.IsVisible && w.deskLayer.AllRendered(),"tray controls and scene");
                            w.ChangeLanguage(2);
                            Check(w.Title=="PurrSeasons" && w.deskLayer!=null,"wallpaper while changing language");
                            break;
                        case 3:
                            Check(w.deskLayer.Inspect() && w.deskLayer.AllRendered(),"translated wallpaper");
                            w.ToggleWallpaper();
                            gone=w.deskLayer==null && w.IsVisible;
                            Check(gone,"stop");
                            timer.Stop(); w.Close();
                            break;
                    }
                }
                catch(Exception e) {problem=e.ToString();timer.Stop();w.Close();}
            };
            app.Run(w);
            Check(problem==null && gone,problem??"desktop test aborted");
            Console.WriteLine("DESKTOP PASS");
        }

        [STAThread]
        public static int Main(string[] args)
        {
            try
            {
                if(args.Length>0 && args[0]=="export") { Preview.Export();return 0; }
                if(args.Length>0 && args[0]=="preview") { Preview.Write(); return 0; }
                if(args.Length>0 && args[0]=="companion") { Preview.Write(true); return 0; }
                if(args.Length>0 && args[0]=="desktop") { DesktopCheck(); return 0; }
                if(args.Length>0 && args[0]=="cat") { CatTest();Console.WriteLine("CAT PASS "+passed);return 0; }
                if(args.Length>0 && args[0]=="audio") { Console.WriteLine("PASS {0} local music checks",AudioChecks.Run()); return 0; }
                if(args.Length>0 && args[0]=="sound") { Preview.Sound(); return 0; }
                if(args.Length>0 && args[0]=="window") WindowChecks();
                else
                {
                    Lang.Use(0);
                    Rules();
                    passed+=MonthChecks.Run();
                    Audio();
                    Render();
                    Editions();
                }
                Console.WriteLine("PASS {0} checks",passed);
                return 0;
            }
            catch(Exception e)
            {
                Console.WriteLine(e);
                return 1;
            }
        }
    }
}
