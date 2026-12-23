using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using B = Lakeside.Brushwork;
using Forms = System.Windows.Forms;
using Glyph = System.Windows.Shapes.Path;

namespace Lakeside
{
    // A playlist stores file paths, never media. Loading it does not open any of the files.
    internal sealed class PlayerPanel : Grid, IDisposable
    {
        const string Extensions = "*.mp3;*.wav;*.m4a;*.flac;*.aac;*.wma";
        const string PlayMark = "M6,4 Q6,2 8,3 L21,11 Q23,12 21,13 L8,21 Q6,22 6,20 Z";
        const string PauseMark = "M5,4 H10 V20 H5Z M14,4 H19 V20 H14Z";
        const string Speaker = "M2,9 H6 L11,5 V19 L6,15 H2 Z M15,9 Q18,12 15,15 M18,6 Q24,12 18,18";
        const string Muted = "M2,9 H6 L11,5 V19 L6,15 H2 Z M16,9 L22,15 M22,9 L16,15";
        static readonly Brush Forest=B.Ink("256657"), Ink=B.Ink("243F43"), Quiet=B.Ink("59726E"), Tint=B.Ink("DFEEE7");
        readonly string[] Orders={
            Lang.Pick("列表循环","清單循環","Repeat all","全曲リピート","전체 반복","Repetir lista"),
            Lang.Pick("单曲循环","單曲循環","Repeat one","1 曲リピート","한 곡 반복","Repetir pista"),
            Lang.Pick("随机播放","隨機播放","Shuffle","シャッフル","무작위 재생","Aleatorio")
        };
        readonly List<string> files=new List<string>();
        readonly Random random=new Random();
        readonly DispatcherTimer timer=new DispatcherTimer { Interval=TimeSpan.FromMilliseconds(350) };
        readonly string settingsPath;
        readonly TextBlock title=Label(null,16,Ink), subtitle=Label(null,12,Quiet), count=Label(null,14,Ink);
        readonly TextBlock elapsed=Label("00:00",11,Quiet), duration=Label("00:00",11,Quiet);
        readonly ListBox list=new ListBox();
        readonly Slider seek=Bar(Lang.Pick("歌曲进度","歌曲進度","Playback position","再生位置","재생 위치","Posición")), volume=Bar(Lang.Pick("音乐音量","音樂音量","Music volume","音楽の音量","음악 볼륨","Volumen"));
        readonly Button play=KeyButton(Lang.Pick("播放","播放","Play","再生","재생","Reproducir"),44), order=KeyButton(Lang.Pick("切换播放顺序","切換播放順序","Playback order","再生順序","재생 순서","Orden de reproducción"),36);
        readonly Button previous=KeyButton(Lang.Pick("上一首","上一首","Previous track","前の曲","이전 곡","Anterior"),36), following=KeyButton(Lang.Pick("下一首","下一首","Next track","次の曲","다음 곡","Siguiente"),36);
        readonly Button speaker=KeyButton(Lang.Pick("音乐静音","音樂靜音","Mute music","ミュート","음소거","Silenciar música"),26), clear=KeyButton(Lang.Pick("清空歌单","清空清單","Clear list","クリア","비우기","Vaciar"),76);
        readonly Grid empty=new Grid();
        MediaPlayer player;
        bool changing, suspended, requested, ready, disposed, modified, confirmClear;
        int current=-1, mode, lastVolume=45, failures;
        string notice;
        double length;
        internal event Action Dismiss;
        internal event Action StateChanged;
        internal bool Playing { get { return requested && ready && !suspended; } }
        internal string TitleText { get { return current<0 ? Lang.Pick("本地音乐","本機音樂","Local music","ローカル音楽","내 음악","Música local") : Path.GetFileNameWithoutExtension(files[current]); } }
        internal int Count { get { return files.Count; } }
        internal int Volume { get { return (int)volume.Value; } set { volume.Value=Math.Max(0,Math.Min(100,value)); } }

        internal PlayerPanel(string settingsFile)
        {
            Width=354;
            Height=426;
            Background=Brushes.Transparent;
            if(!string.IsNullOrEmpty(settingsFile))
                settingsPath=Path.Combine(Path.GetDirectoryName(Path.GetFullPath(settingsFile)),"playlist.v1");
            LayoutPanel();
            changing=true;
            Volume=lastVolume;
            Read();
            Rebuild();
            changing=false;
            UpdateVolume();
            UpdateOrder();
            Refresh();
            timer.Tick+=delegate { UpdatePosition(); };
            IsVisibleChanged+=delegate {
                if(!IsVisible) { confirmClear=false; UpdateClear(); }
                UpdateTimer();
            };
        }

        static TextBlock Label(string text,double size,Brush brush)
        {
            return new TextBlock { Text=text, FontSize=size, Foreground=brush, VerticalAlignment=VerticalAlignment.Center,
                TextTrimming=TextTrimming.CharacterEllipsis };
        }

        static UIElement Mark(string path,Brush brush,bool solid=false,double size=20)
        {
            var glyph=new Glyph { Data=B.Shape(path), Stroke=solid?null:brush, Fill=solid?brush:null,
                StrokeThickness=1.9, StrokeLineJoin=PenLineJoin.Round, StrokeStartLineCap=PenLineCap.Round,
                StrokeEndLineCap=PenLineCap.Round };
            var area=new Canvas { Width=24, Height=24 };
            area.Children.Add(glyph);
            return new Viewbox { Width=size, Height=size, Child=area };
        }

        static void NameOf(Button button,string name)
        {
            AutomationProperties.SetName(button,name);
            button.ToolTip=name;
        }

        static Button KeyButton(string name,double width)
        {
            var button=new Button { Width=width, MinWidth=0, Height=34, Cursor=Cursors.Hand,
                Background=Brushes.Transparent, Foreground=Ink, FontSize=13 };
            NameOf(button,name);
            // Use the same rounded controls when hosted outside the main view.
            var shell=new FrameworkElementFactory(typeof(Border));
            shell.SetValue(Border.CornerRadiusProperty,new CornerRadius(24));
            shell.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Button.BackgroundProperty));
            var content=new FrameworkElementFactory(typeof(ContentPresenter));
            content.SetValue(VerticalAlignmentProperty,VerticalAlignment.Center);
            content.SetValue(HorizontalAlignmentProperty,HorizontalAlignment.Center);
            shell.AppendChild(content);
            var template=new ControlTemplate(typeof(Button)) { VisualTree=shell };
            foreach(var prop in new[]{IsMouseOverProperty,IsKeyboardFocusedProperty,IsEnabledProperty})
            {
                bool enabled=prop==IsEnabledProperty;
                var trigger=new Trigger { Property=prop, Value=!enabled };
                trigger.Setters.Add(new Setter(OpacityProperty,enabled?.38:.72));
                template.Triggers.Add(trigger);
            }
            button.Template=template;
            return button;
        }

        static Button AddButton(string text,string path,bool primary)
        {
            var b=KeyButton(text,150);
            var ink=primary?Brushes.White:Forest;
            b.Background=primary?Forest:Tint;
            b.Height=37;
            var row=new StackPanel { Orientation=Orientation.Horizontal };
            row.Children.Add(Mark(path,ink,false,18));
            var label=Label(text,14,ink);
            label.Margin=new Thickness(7,0,0,0);
            row.Children.Add(label);
            b.Content=row;
            return b;
        }

        static Slider Bar(string name)
        {
            var slider=new Slider { Maximum=100, Height=24, IsMoveToPointEnabled=true, Cursor=Cursors.Hand };
            AutomationProperties.SetName(slider,name);
            var track=new FrameworkElementFactory(typeof(LakeTrack),"PART_Track");
            slider.Template=new ControlTemplate(typeof(Slider)) { VisualTree=track };
            return slider;
        }

        public sealed class LakeTrack : Track
        {
            public LakeTrack()
            {
                var thumb=new FrameworkElementFactory(typeof(System.Windows.Shapes.Ellipse));
                thumb.SetValue(System.Windows.Shapes.Shape.FillProperty,Brushes.White);
                thumb.SetValue(System.Windows.Shapes.Shape.StrokeProperty,Forest);
                thumb.SetValue(System.Windows.Shapes.Shape.StrokeThicknessProperty,2.5);
                for(int i=0;i<2;i++)
                {
                    var band=new FrameworkElementFactory(typeof(Border));
                    band.SetValue(HeightProperty,4.0);
                    band.SetValue(Border.CornerRadiusProperty,new CornerRadius(3));
                    band.SetValue(Border.BackgroundProperty,i==0?Forest:Tint);
                    band.SetValue(MarginProperty,i==0?new Thickness(0,0,-7,0):new Thickness(-7,0,0,0));
                    var item=new RepeatButton { Template=new ControlTemplate(typeof(RepeatButton)){ VisualTree=band },
                        Command=i==0?Slider.DecreaseLarge:Slider.IncreaseLarge };
                    if(i==0) DecreaseRepeatButton=item; else IncreaseRepeatButton=item;
                }
                Thumb=new Thumb { Width=14, Height=14, Template=new ControlTemplate(typeof(Thumb)){VisualTree=thumb} };
            }
        }

        static void At(Grid container, FrameworkElement item, double x,double y,double width,double height)
        {
            item.HorizontalAlignment=HorizontalAlignment.Left;
            item.VerticalAlignment=VerticalAlignment.Top;
            item.Margin=new Thickness(x,y,0,0);
            item.Width=width; item.Height=height;
            container.Children.Add(item);
        }

        void LayoutPanel()
        {
            Children.Add(new Border { CornerRadius=new CornerRadius(24), Background=B.Ink("FCFFFEF8"),
                BorderBrush=Brushes.White, BorderThickness=new Thickness(1),
                Effect=new DropShadowEffect { Color=Color.FromRgb(21,45,62), Opacity=.22, BlurRadius=21, ShadowDepth=4, Direction=270 } });
            var heading=Label(Lang.Pick("本地音乐","本機音樂","Local music","ローカル音楽","내 음악","Música local"),18,Ink);
            heading.FontWeight=FontWeights.SemiBold;
            At(this,heading,22,18,200,28);
            var close=KeyButton(Lang.Pick("收起音乐","收起音樂","Close player","閉じる","닫기","Cerrar reproductor"),34);
            close.Content=Mark("M5,5 L19,19 M5,19 L19,5",Ink);
            close.Click+=delegate { if(Dismiss!=null) Dismiss(); };
            At(this,close,304,14,34,34);

            // A little vinyl record in the same lake-and-sunset palette as the application icon.
            var cover=new Grid();
            var wheel=new System.Windows.Shapes.Ellipse {
                Fill=new LinearGradientBrush(Color.FromRgb(80,141,122),Color.FromRgb(22,66,62),45) };
            cover.Children.Add(wheel);
            foreach(int size in new[]{40,46,52})
                cover.Children.Add(new System.Windows.Shapes.Ellipse { Width=size, Height=size, Stroke=B.Ink("30FFFFFF"),StrokeThickness=.8 });
            cover.Children.Add(new System.Windows.Shapes.Ellipse { Width=32,Height=32,Fill=B.Ink("F7CB87") });
            cover.Children.Add(Mark("M9,17 V6 L19,4 V15 M9,9 L19,7 M9,17 A3,2.5 0 1 1 3,17 A3,2.5 0 1 1 9,17 M19,15 A3,2.5 0 1 1 13,15 A3,2.5 0 1 1 19,15",Ink));
            At(this,cover,22,58,58,58);
            title.FontWeight=FontWeights.SemiBold;
            At(this,title,94,62,238,26);
            At(this,subtitle,94,91,238,22);

            duration.TextAlignment=TextAlignment.Right;
            At(this,elapsed,22,133,45,18);
            At(this,seek,68,127,218,24);
            At(this,duration,287,133,45,18);
            seek.ValueChanged+=delegate {
                if(changing || !ready || length<=0) return;
                player.Position=TimeSpan.FromSeconds(seek.Value);
                elapsed.Text=TimeLabel(seek.Value);
            };
            previous.Content=Mark("M5,5 H7 V19 H5 Z M19,4 L8,12 L19,20 Z",Ink,true);
            following.Content=Mark("M17,5 H19 V19 H17 Z M5,4 L16,12 L5,20 Z",Ink,true);
            play.Background=Forest;
            At(this,order,17,163,35,36);
            At(this,previous,58,163,36,36);
            At(this,play,100,159,44,44);
            At(this,following,150,163,36,36);
            At(this,speaker,200,165,26,32);
            At(this,volume,232,169,100,24);
            play.Click+=delegate { TogglePlay(); };
            previous.Click+=delegate { Skip(-1); };
            following.Click+=delegate { Next(); };
            order.Click+=delegate { mode=(mode+1)%3; modified=true; UpdateOrder(); };
            speaker.Click+=delegate { Volume=Volume>0?0:lastVolume; };
            volume.TickFrequency=1;
            volume.IsSnapToTickEnabled=true;
            volume.ValueChanged+=delegate { if(!changing) { modified=true; UpdateVolume(); } };

            At(this,new Border { Background=B.Ink("DDE7DF") },22,216,310,1);
            count.FontWeight=FontWeights.SemiBold;
            At(this,count,22,228,194,25);
            clear.Foreground=Quiet;
            clear.Click+=delegate {
                if(!confirmClear) { confirmClear=true; UpdateClear(); }
                else ClearList();
            };
            At(this,clear,265,221,76,33);
            ListLayout();
            At(this,list,16,256,322,102);
            empty.Children.Add(new Border { Background=B.Ink("F1F5ED"), CornerRadius=new CornerRadius(15) });
            var hint=new StackPanel { HorizontalAlignment=HorizontalAlignment.Center, VerticalAlignment=VerticalAlignment.Center };
            var symbol=Mark("M2,11 V14 M6,7 V18 M10,3 V21 M14,6 V18 M18,9 V15 M22,11 V13",B.Ink("709888"),false,26);
            hint.Children.Add(symbol);
            var prompt=Label(Lang.Pick("从电脑添加歌曲或选择文件夹","從電腦加入歌曲或選取資料夾","Add songs or a folder from this PC","曲またはフォルダーを追加","PC에서 곡이나 폴더를 추가하세요","Añade canciones o una carpeta del PC"),13,Quiet);
            prompt.Margin=new Thickness(0,9,0,0);
            hint.Children.Add(prompt);
            empty.Children.Add(hint);
            At(this,empty,22,256,310,101);
            var add=AddButton(Lang.Pick("添加歌曲","加入歌曲","Add songs","曲を追加","곡 추가","Añadir pistas"),"M3,12 H15 M9,6 V18 M15,18 A3,2.5 0 1 1 21,18 A3,2.5 0 1 1 15,18 M21,18 V4 L16,5",true);
            var folder=AddButton(Lang.Pick("添加文件夹","加入資料夾","Add folder","フォルダー追加","폴더 추가","Añadir carpeta"),"M2,6 Q2,4 4,4 H9 L12,7 H20 Q22,7 22,9 V18 Q22,20 20,20 H4 Q2,20 2,18 Z M8,13 H16 M12,10 V16",false);
            add.Click+=delegate { ChooseFiles(); };
            folder.Click+=delegate { ChooseFolder(); };
            At(this,add,22,371,150,37);
            At(this,folder,182,371,150,37);
        }

        void ListLayout()
        {
            list.BorderThickness=new Thickness(0);
            list.Background=Brushes.Transparent;
            list.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty,ScrollBarVisibility.Disabled);
            list.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty,ScrollBarVisibility.Auto);
            list.SetValue(VirtualizingStackPanel.VirtualizationModeProperty,VirtualizationMode.Recycling);
            AutomationProperties.SetName(list,Lang.Pick("本地歌单","本機播放清單","Local playlist","プレイリスト","재생 목록","Lista local"));
            var edge=new FrameworkElementFactory(typeof(Border),"Row");
            edge.SetValue(HeightProperty,34.0);
            edge.SetValue(Border.CornerRadiusProperty,new CornerRadius(10));
            edge.SetValue(Border.BackgroundProperty,Brushes.Transparent);
            edge.SetValue(CursorProperty,Cursors.Hand);
            var row=new FrameworkElementFactory(typeof(Grid));
            var name=new FrameworkElementFactory(typeof(TextBlock));
            name.SetValue(TextBlock.TextProperty,new TemplateBindingExtension(ContentControl.ContentProperty));
            name.SetValue(TextBlock.TextTrimmingProperty,TextTrimming.CharacterEllipsis);
            name.SetValue(VerticalAlignmentProperty,VerticalAlignment.Center);
            name.SetValue(MarginProperty,new Thickness(10,0,34,0));
            name.SetValue(TextBlock.FontSizeProperty,13.0);
            row.AppendChild(name);
            var remove=new FrameworkElementFactory(typeof(Button));
            remove.SetValue(Button.ContentProperty,"×");
            remove.SetValue(WidthProperty,30.0);
            remove.SetValue(MinWidthProperty,0.0);
            remove.SetValue(HeightProperty,30.0);
            remove.SetValue(MarginProperty,new Thickness(0,0,2,0));
            remove.SetValue(Button.TemplateProperty,clear.Template);
            remove.SetValue(HorizontalAlignmentProperty,HorizontalAlignment.Right);
            remove.SetValue(Button.BackgroundProperty,Brushes.Transparent);
            remove.SetValue(Button.ForegroundProperty,Quiet);
            remove.SetValue(ToolTipProperty,Lang.Pick("从歌单移出，保留原文件","只從清單移除，保留原檔","Remove from list, keep file","曲をリストからのみ削除","목록에서만 삭제","Quitar de la lista y conservar el archivo"));
            remove.SetValue(AutomationProperties.NameProperty,Lang.Pick("从歌单移出","從清單移除","Remove from list","リストから削除","목록에서 삭제","Quitar de la lista"));
            remove.AddHandler(Button.ClickEvent,new RoutedEventHandler(delegate(object sender,RoutedEventArgs e) {
                var item=ItemsControl.ContainerFromElement(list,(DependencyObject)sender);
                if(item!=null) Remove(list.ItemContainerGenerator.IndexFromContainer(item));
            }));
            row.AppendChild(remove);
            edge.AppendChild(row);
            var template=new ControlTemplate(typeof(ListBoxItem)){VisualTree=edge};
            var hover=new Trigger { Property=IsMouseOverProperty, Value=true };
            hover.Setters.Add(new Setter(Border.BackgroundProperty,B.Ink("F1F5ED"),"Row"));
            template.Triggers.Add(hover);
            var active=new Trigger { Property=ListBoxItem.IsSelectedProperty, Value=true };
            active.Setters.Add(new Setter(Border.BackgroundProperty,Tint,"Row"));
            active.Setters.Add(new Setter(ListBoxItem.ForegroundProperty,Forest));
            template.Triggers.Add(active);
            var style=new Style(typeof(ListBoxItem));
            style.Setters.Add(new Setter(ListBoxItem.TemplateProperty,template));
            style.Setters.Add(new Setter(ListBoxItem.ForegroundProperty,Ink));
            list.ItemContainerStyle=style;
            list.SelectionChanged+=delegate {
                if(!changing && list.SelectedIndex>=0) Start(list.SelectedIndex);
            };
            list.PreviewMouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e) {
                var source=e.OriginalSource as DependencyObject;
                if(source==null) return;
                var item=ItemsControl.ContainerFromElement(list,source) as ListBoxItem;
                if(item==null || !item.IsSelected) return;
                for(var p=source;p!=null && p!=item;p=VisualTreeHelper.GetParent(p))
                    if(p is Button) return;
                e.Handled=true;
                TogglePlay();
            };
        }

        void UpdateVolume()
        {
            if(player!=null) player.Volume=Volume/100.0;
            if(Volume>0) lastVolume=Volume;
            speaker.Content=Mark(Volume>0?Speaker:Muted,Ink,false,19);
            NameOf(speaker,Volume>0?Lang.Pick("音乐静音","音樂靜音","Mute music","ミュート","음소거","Silenciar música"):Lang.Pick("恢复音乐音量","恢復音樂音量","Unmute music","ミュートを解除","음소거 해제","Activar sonido"));
            volume.ToolTip=Lang.Pick("音乐音量","音樂音量","Music volume","音楽の音量","음악 볼륨","Volumen")+" "+Volume+"%";
        }

        void UpdateOrder()
        {
            NameOf(order,Orders[mode]+Lang.Pick(" · 点击切换"," · 點選切換"," · Change mode"," · 押して変更"," · 모드 전환"," · Cambiar modo"));
            string path=mode==2?"M3,6 H6 Q8,6 11,12 T17,18 H21 M17,15 L21,18 17,21 M3,18 H6 Q8,18 9,15 M13,9 Q15,6 17,6 H21 M17,3 L21,6 17,9":
                "M3,11 V9 Q3,5 7,5 H20 M17,2 L20,5 17,8 M21,13 V15 Q21,19 17,19 H4 M7,16 L4,19 7,22";
            if(mode==1) path+=" M10,11 L12,9 V15";
            order.Content=Mark(path,mode==0?Ink:Forest);
            order.Background=mode==0?Brushes.Transparent:Tint;
        }

        void UpdateClear()
        {
            clear.IsEnabled=Count!=0;
            clear.Content=confirmClear?Lang.Pick("确认清空","確認清空","Confirm","確定","확인","Confirmar"):Lang.Pick("清空歌单","清空清單","Clear list","クリア","비우기","Vaciar");
            clear.Foreground=confirmClear?B.Ink("B04734"):Quiet;
            NameOf(clear,confirmClear?Lang.Pick("再次点击清空歌单，保留原文件","再次點選清空清單，保留原檔","Click again to clear list and keep files","もう一度押すとリストのみ消去します","한번 더 눌러 목록만 비우기","Pulsa otra vez para vaciar la lista y conservar los archivos"):Lang.Pick("清空歌单","清空清單","Clear list","クリア","비우기","Vaciar"));
        }

        string Status()
        {
            if(notice!=null) return notice;
            if(Count==0) return "MP3 · WAV · M4A · FLAC";
            string label;
            if(requested && !suspended)
                label=ready?Lang.Pick("正在播放","播放中","Playing","再生中","재생 중","Reproduciendo")
                    :Lang.Pick("正在打开…","正在開啟…","Opening…","読込中…","여는 중…","Abriendo…");
            else if(player==null && !requested)
                label=Lang.Pick("待播放","待播放","Ready","再生待ち","준비됨","Lista");
            else label=Lang.Pick("已暂停","已暫停","Paused","一時停止中","일시 정지","En pausa");
            return label+"   ·   "+(current+1)+" / "+Count;
        }

        void Refresh()
        {
            confirmClear=false;
            UpdateClear();
            bool emptyList=Count==0;
            empty.Visibility=emptyList?Visibility.Visible:Visibility.Collapsed;
            list.Visibility=emptyList?Visibility.Collapsed:Visibility.Visible;
            count.Text=Lang.Pick("歌单","歌單","Playlist","プレイリスト","재생 목록","Lista")+"  ·  "+Count;
            title.Text=emptyList?Lang.Pick("选几首喜欢的歌","選幾首喜歡的歌","Choose your music","好きな曲を選ぼう","좋아하는 음악 선택","Elige tu música"):TitleText;
            title.ToolTip=emptyList?null:files[current];
            subtitle.Text=Status();
            subtitle.ToolTip=notice;
            play.Content=Mark(requested?PauseMark:PlayMark,Brushes.White,true,22);
            NameOf(play,requested?Lang.Pick("暂停","暫停","Pause","一時停止","일시 정지","Pausa"):(emptyList?Lang.Pick("选择歌曲并播放","選取歌曲並播放","Choose and play","曲を選択して再生","선택 후 재생","Elegir y reproducir"):Lang.Pick("播放","播放","Play","再生","재생","Reproducir")));
            previous.IsEnabled=following.IsEnabled=!emptyList;
            seek.IsEnabled=ready && length>0;
            changing=true;
            list.SelectedIndex=current;
            if(current>=0) list.ScrollIntoView(list.Items[current]);
            changing=false;
            UpdatePosition();
            UpdateTimer();
            if(StateChanged!=null) StateChanged();
        }

        void Rebuild()
        {
            changing=true;
            var rows=new string[Count];
            for(int i=0;i<Count;i++) rows[i]=(i+1).ToString("00")+"    "+Path.GetFileNameWithoutExtension(files[i]);
            list.ItemsSource=rows;
            list.SelectedIndex=current;
            changing=false;
        }

        void UpdateTimer()
        {
            if(!disposed && Playing && IsVisible) timer.Start(); else timer.Stop();
        }

        static string TimeLabel(double seconds)
        {
            int secs=(int)Math.Max(0,seconds);
            return (secs/60).ToString("00")+":"+(secs%60).ToString("00");
        }

        void UpdatePosition()
        {
            if(seek.IsMouseCaptureWithin) return;
            changing=true;
            seek.Maximum=length>0?length:1;
            seek.Value=ready && length>0?Math.Min(player.Position.TotalSeconds,length):0;
            elapsed.Text=TimeLabel(seek.Value);
            duration.Text=TimeLabel(length);
            changing=false;
        }

        // Only absolute local files can enter the queue. Do not search any libraries on startup.
        static bool Supported(string path)
        {
            return !string.IsNullOrWhiteSpace(path) && path.Length>3 && char.IsLetter(path[0]) &&
                path[1]==':' && path[2]=='\\' && path.IndexOfAny(Path.GetInvalidPathChars())<0 &&
                path.IndexOf(':',2)<0 && (Extensions+";").IndexOf("*"+Path.GetExtension(path)+";",StringComparison.OrdinalIgnoreCase)>=0;
        }

        static bool Local(string path)
        {
            if(path.Length<3 || path[1]!=':' || path[2]!='\\') return false;
            var kind=new DriveInfo(path.Substring(0,3)).DriveType;
            return kind==DriveType.Fixed || kind==DriveType.Removable ||
                kind==DriveType.Ram || kind==DriveType.CDRom;
        }

        void ChooseFiles()
        {
            var dialog=new Microsoft.Win32.OpenFileDialog { Title=Lang.Pick("添加本地歌曲","加入本機歌曲","Add local songs","曲を追加","내 음악 추가","Añadir pistas locales"), Filter=Lang.Pick("本地音乐","本機音樂","Local music","ローカル音楽","내 음악","Música local")+"|"+Extensions, Multiselect=true, CheckFileExists=true };
            if(dialog.ShowDialog(Window.GetWindow(this))==true) AddFiles(dialog.FileNames);
        }

        void ChooseFolder()
        {
            using(var dialog=new Forms.FolderBrowserDialog {
                Description=Lang.Pick("选择音乐文件夹，仅读取当前目录中的歌曲","選取音樂資料夾，僅讀取這一層的歌曲","Select a music folder. Subfolders are skipped.","音楽フォルダーを選択。サブフォルダーは除きます。","음악 폴더를 선택하세요. 하위 폴더는 제외됩니다.","Elige la carpeta de música. Se omiten las subcarpetas."), ShowNewFolderButton=false })
            {
                if(dialog.ShowDialog()!=Forms.DialogResult.OK) return;
                try
                {
                    if(Local(dialog.SelectedPath))
                    {
                        string[] names=Directory.GetFiles(dialog.SelectedPath,"*",SearchOption.TopDirectoryOnly);
                        Array.Sort(names,StringComparer.CurrentCultureIgnoreCase);
                        AddFiles(names);
                        return;
                    }
                }
                catch(IOException) { }
                catch(UnauthorizedAccessException) { }
                notice=Lang.Pick("请选择可读取的本地文件夹","請選取可讀取的本機資料夾","Choose an accessible local folder","読めるフォルダーを選択してください","읽을 수 있는 로컬 폴더를 선택하세요","Elige una carpeta local accesible");
                Refresh();
            }
        }

        internal void AddFiles(IEnumerable<string> selected)
        {
            var known=new HashSet<string>(files,StringComparer.OrdinalIgnoreCase);
            int before=Count;
            var drives=new Dictionary<char,bool>();
            foreach(string f in selected)
            {
                if(!Supported(f) || !known.Add(f)) continue;
                try
                {
                    bool local;
                    if(!drives.TryGetValue(f[0],out local)) drives[f[0]]=local=Local(f);
                    if(local) files.Add(f);
                }
                catch(IOException) { }
                catch(UnauthorizedAccessException) { }
            }
            if(Count==before) notice=Lang.Pick("没有新的可添加本地歌曲","沒有可加入的新歌曲","No new local tracks found","追加できる曲がありません","추가할 새 곡이 없습니다","No hay pistas nuevas");
            else
            {
                notice=Lang.Pick("已添加","已加入","Tracks added","追加した曲","추가한 곡","Pistas añadidas")+"  ·  "+(Count-before);
                modified=true;
                if(current<0) current=0;
                Rebuild();
            }
            Refresh();
        }

        internal void Remove(int index)
        {
            if(index<0 || index>=Count) return;
            bool restart=index==current && requested;
            if(index==current) ReleasePlayer();
            files.RemoveAt(index);
            if(index<current || current==Count) current--;
            modified=true;
            notice=null;
            Rebuild();
            if(restart && Count>0) Start(current); else Refresh();
        }

        internal void ClearList()
        {
            ReleasePlayer();
            files.Clear();
            current=-1;
            modified=true;
            notice=null;
            Rebuild();
            Refresh();
        }

        void ReleasePlayer()
        {
            timer.Stop();
            var prior=player;
            player=null;
            ready=requested=false;
            length=0;
            if(prior==null) return;
            prior.MediaOpened-=Opened;
            prior.MediaEnded-=Ended;
            prior.MediaFailed-=Failed;
            prior.Close();
        }

        void Start(int index,bool retry=false)
        {
            if(disposed || index<0 || index>=Count) return;
            ReleasePlayer();
            if(!retry) failures=0;
            modified=true;
            current=index;
            notice=null;
            requested=true;
            string path=files[index];
            try
            {
                if(Local(path) && File.Exists(path))
                {
                    player=new MediaPlayer { Volume=Volume/100.0 };
                    player.MediaOpened+=Opened;
                    player.MediaEnded+=Ended;
                    player.MediaFailed+=Failed;
                    player.Open(new Uri(path,UriKind.Absolute));
                    Refresh();
                    return;
                }
            }
            catch(IOException) { }
            catch(UnauthorizedAccessException) { }
            catch(InvalidOperationException) { }
            catch(ArgumentException) { }
            catch(FormatException) { }
            catch(System.Runtime.InteropServices.COMException) { }
            catch(NotSupportedException) { }
            Fail();
        }

        void Fail()
        {
            ReleasePlayer();
            if(++failures>=Count)
            {
                notice=Lang.Pick("无法播放，请检查文件位置或音频格式","無法播放，請檢查檔案位置或格式","Check the file location or format","ファイルの場所と形式を確認してください","파일 위치와 형식을 확인하세요","Comprueba el archivo y su formato");
                Refresh();
                return;
            }
            requested=true;
            notice=Lang.Pick("此文件不可用，正在跳过","檔案無法播放，正在跳過","Skipping unavailable file","再生できないファイルをスキップ","재생할 수 없어 건너뛰는 중","Se omite la pista no disponible");
            Refresh();
            int track=current;
            Dispatcher.BeginInvoke(new Action(delegate {
                if(requested && player==null && !disposed && current==track && Count>0)
                    Start((current+1)%Count,true);
            }),DispatcherPriority.Background);
        }

        void Opened(object sender,EventArgs e)
        {
            if(sender!=player) return;
            if(!player.HasAudio || player.HasVideo) { Fail(); return; }
            ready=true;
            length=player.NaturalDuration.HasTimeSpan?player.NaturalDuration.TimeSpan.TotalSeconds:0;
            notice=null;
            if(requested && !suspended) player.Play();
            Refresh();
        }

        void Failed(object sender,ExceptionEventArgs e) { if(sender==player) Fail(); }
        void Ended(object sender,EventArgs e)
        {
            if(sender!=player || !requested) return;
            if(mode==1 || Count==1) Start(current); else Next();
        }

        internal void TogglePlay()
        {
            if(disposed) return;
            if(Count==0) ChooseFiles();
            if(Count==0) return;
            if(player==null && !requested) { Start(current); return; }
            requested=!requested;
            notice=null;
            if(ready)
            {
                if(requested && !suspended) player.Play();
                else player.Pause();
            }
            Refresh();
        }

        internal void Suspend(bool suspend)
        {
            if(disposed || suspended==suspend) return;
            suspended=suspend;
            if(ready && requested)
            {
                if(suspended) player.Pause(); else player.Play();
            }
            Refresh();
        }

        internal void Next() { Skip(1); }

        void Skip(int dir)
        {
            if(Count==0) return;
            int offset=mode==2 && Count>1?random.Next(1,Count):dir;
            Start((current+offset+Count)%Count);
        }

        void Read()
        {
            if(settingsPath==null || !File.Exists(settingsPath)) return;
            try
            {
                var lines=File.ReadAllLines(settingsPath,Encoding.UTF8);
                if(lines.Length<3) return;
                int v;
                if(int.TryParse(lines[0],out v)) Volume=v;
                if(int.TryParse(lines[1],out v) && v>=0 && v<3) mode=v;
                var known=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for(int i=3;i<lines.Length;i++)
                    if(Supported(lines[i]) && known.Add(lines[i])) files.Add(lines[i]);
                if(Count>0) current=int.TryParse(lines[2],out v) && v>=0 && v<Count?v:0;
            }
            catch(IOException) { }
            catch(UnauthorizedAccessException) { }
        }

        public void Dispose()
        {
            if(disposed) return;
            disposed=true;
            ReleasePlayer();
            if(settingsPath==null || !modified) return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(settingsPath));
                var lines=new List<string> { Volume.ToString(),mode.ToString(),current.ToString() };
                lines.AddRange(files);
                File.WriteAllLines(settingsPath,lines,Encoding.UTF8);
            }
            catch(IOException) { }
            catch(UnauthorizedAccessException) { }
        }
    }
}
