using System;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace Lakeside
{
    // All dates are civil dates. In particular, never convert a selected day through
    // the host's time zone: the Chinese solar terms use the UTC+8 calendar.
    internal static class ChineseDates
    {
        internal const int FirstYear=1901, LastYear=2100;
        static readonly ChineseLunisolarCalendar Lunar=new ChineseLunisolarCalendar();
        static readonly string[] Days={
            "", "初一","初二","初三","初四","初五","初六","初七","初八","初九","初十",
            "十一","十二","十三","十四","十五","十六","十七","十八","十九","二十",
            "廿一","廿二","廿三","廿四","廿五","廿六","廿七","廿八","廿九","三十" };
        static readonly string[] Terms={
            "春分","清明","谷雨","立夏","小满","芒种","夏至","小暑","大暑","立秋","处暑","白露",
            "秋分","寒露","霜降","立冬","小雪","大雪","冬至","小寒","大寒","立春","雨水","惊蛰" };

        internal struct Info
        {
            internal string Month, Day, Festival;
            internal string Full { get { return Month+Day; } }
            internal string Short { get { return Day=="初一" ? Month : Day; } }
        }

        internal static Info Read(DateTime date)
        {
            string festival="";
            switch(date.Month*100+date.Day)
            {
                case 101: festival="元旦"; break;
                case 501: festival="劳动节"; break;
                case 601: festival="儿童节"; break;
                case 1001: festival="国庆节"; break;
            }
            if(date<Lunar.MinSupportedDateTime || date>Lunar.MaxSupportedDateTime)
                return new Info { Month="",Day="",Festival=festival };

            int year=Lunar.GetYear(date), ordinal=Lunar.GetMonth(date);
            int leap=Lunar.GetLeapMonth(year), day=Lunar.GetDayOfMonth(date);
            int month=leap>0 && ordinal>=leap ? ordinal-1 : ordinal;
            if(ordinal!=leap)
            {
                switch(month*100+day)
                {
                    case 101: festival="春节"; break;
                    case 115: festival="元宵节"; break;
                    case 202: festival="龙抬头"; break;
                    case 505: festival="端午节"; break;
                    case 707: festival="七夕"; break;
                    case 815: festival="中秋节"; break;
                    case 909: festival="重阳节"; break;
                    case 1208: festival="腊八节"; break;
                }
            }
            if(month==12 && day>=29 && ordinal==Lunar.GetMonthsInYear(year) &&
               day==Lunar.GetDaysInMonth(year,ordinal)) festival="除夕";
            string name=(ordinal==leap?"闰":"")+"正二三四五六七八九十冬腊"[month-1]+"月";
            return new Info { Month=name, Day=Days[day], Festival=festival };
        }

        // Abridged Earth heliocentric longitude, VSOP87 (NREL/TP-560-34302,
        // appendix A.4). Triples are amplitude, phase and frequency per millennium.
        static readonly double[] L0={
            175347046,0,0, 3341656,4.6692568,6283.07585, 34894,4.6261,12566.1517,
            3497,2.7441,5753.3849, 3418,2.8289,3.5231, 3136,3.6277,77713.7715,
            2676,4.4181,7860.4194, 2343,6.1352,3930.2097, 1324,.7425,11506.7698,
            1273,2.0371,529.691, 1199,1.1096,1577.3435, 990,5.233,5884.927,
            902,2.045,26.298, 857,3.508,398.149, 780,1.179,5223.694, 753,2.533,5507.553,
            505,4.583,18849.228, 492,4.205,775.523, 357,2.92,.067, 317,5.849,11790.629,
            284,1.899,796.298, 271,.315,10977.079, 243,.345,5486.778, 206,4.806,2544.314,
            205,1.869,5573.143, 202,2.458,6069.777, 156,.833,213.299, 132,3.411,2942.463,
            126,1.083,20.775, 115,.645,.98, 103,.636,4694.003, 102,.976,15720.839,
            102,4.267,7.114, 99,6.21,2146.17, 98,.68,155.42, 86,5.98,161000.69,
            85,1.3,6275.96, 85,3.67,71430.7, 80,1.81,17260.15, 79,3.04,12036.46,
            75,1.76,5088.63, 74,3.5,3154.69, 74,4.68,801.82, 70,.83,9437.76,
            62,3.98,8827.39, 61,1.82,7084.9, 57,2.78,6286.6, 56,4.39,14143.5,
            56,3.47,6279.55, 52,.19,12139.55, 52,1.33,1748.02, 51,.28,5856.48,
            49,.49,1194.45, 41,5.37,8429.24, 41,2.4,19651.05, 39,6.17,10447.39,
            37,6.04,10213.29, 37,2.57,1059.38, 36,1.71,2352.87, 36,1.78,6812.77,
            33,.59,17789.85, 30,.44,83996.85, 30,2.74,1349.87, 25,3.16,4690.48 };
        static readonly double[] L1={
            628331966747,0,0, 206059,2.678235,6283.07585, 4303,2.6351,12566.1517,
            425,1.59,3.523, 119,5.796,26.298, 109,2.966,1577.344, 93,2.59,18849.23,
            72,1.14,529.69, 68,1.87,398.15, 67,4.41,5507.55, 59,2.89,5223.69,
            56,2.17,155.42, 45,.4,796.3, 36,.47,775.52, 29,2.65,7.11 };
        static readonly double[] L2={52919,0,0, 8720,1.0721,6283.0758, 309,.867,12566.152};
        static double Series(double[] coefficients,double t)
        {
            double sum=0;
            for(int i=0;i<coefficients.Length;i+=3)
                sum+=coefficients[i]*Math.Cos(coefficients[i+1]+t*coefficients[i+2]);
            return sum;
        }

        // Interpolate approximate TT - UT seconds at decade boundaries. Future
        // values are projections. A crossing very near midnight may move a day.
        static readonly double[] DeltaT={
            -3,10,21,24,24,29,33,40,51,57,64,66,69,73,84,93,113,135,157,180,203,227 };
        static readonly DateTime J2000=new DateTime(2000,1,1,12,0,0);
        static int SolarSector(DateTime midnight)
        {
            double decade=(midnight.Year-1900+(midnight.DayOfYear-1)/365.25)/10;
            int k=(int)decade;
            double seconds=DeltaT[k]+(decade-k)*(DeltaT[k+1]-DeltaT[k]);
            double t=((midnight-J2000).TotalDays-8.0/24+seconds/86400)/365250;
            double longitude=Series(L0,t)+t*(Series(L1,t)+t*Series(L2,t));
            const double rad=Math.PI/180;
            double node=(125.04452-19341.36261*t)*rad;
            double solar=(280.4665+360007.698*t)*rad;
            double lunar=(218.3165+4812678.813*t)*rad;
            double nutation=-17.20*Math.Sin(node)-1.32*Math.Sin(2*solar)
                            -.23*Math.Sin(2*lunar)+.21*Math.Sin(2*node);
            double apparent=longitude*1e-8/rad+180+(nutation-20.58)/3600;
            return ((int)Math.Floor(apparent/15)%24+24)%24;
        }

        internal static string Term(DateTime date)
        {
            if(date.Year<FirstYear || date.Year>LastYear) return "";
            DateTime d=date.Date;
            int start=SolarSector(d), end=SolarSector(d.AddDays(1));
            return start==end ? "" : Terms[end];
        }
    }

    internal sealed class MonthPanel : Grid
    {
        internal event Action Dismiss;
        internal event Action PinChanged;
        internal readonly Button PinButton;
        internal FrameworkElement Handle { get; private set; }
        internal event Action<DateTime> Preview;
        internal static string LunarLabel(DateTime day)
        {
            return Lang.Id<2 ? Traditional(ChineseDates.Read(day).Full) : "";
        }
        internal static string Term(DateTime day) { return ChineseDates.Term(day); }
        internal static string LocalTerm(DateTime day) { return Lang.Id<2 ? Traditional(Term(day)) : ""; }
        internal DateTime Selected { get; private set; }
        DateTime today;
        readonly int weekStart;
        static string TodayText { get { return Lang.Pick("今天","今天","Today","今日","오늘","Hoy"); } }

        // Only the finite vocabulary of the lunar calendar needs conversion.
        static string Traditional(string text)
        {
            if(Lang.Id!=1) return text;
            return text.Replace('闰','閏').Replace('腊','臘').Replace('节','節').Replace('儿','兒')
                       .Replace('劳','勞').Replace('动','動').Replace('国','國').Replace('庆','慶')
                       .Replace('龙','龍').Replace('头','頭').Replace('阳','陽').Replace('惊','驚')
                       .Replace('蛰','蟄').Replace('谷','穀').Replace('满','滿').Replace('种','種')
                       .Replace('处','處').Replace('农','農').Replace('历','曆');
        }

        static string CalendarText(DateTime day,string pattern)
        {
            string text=day.ToString(pattern,Lang.Culture);
            return Lang.Id==5 ? text.Substring(0,1).ToUpper(Lang.Culture)+text.Substring(1) : text;
        }

        static readonly Brush Ink=ColorOf("203F41"), Green=ColorOf("276B59"), Red=ColorOf("B74935"),
            Muted=ColorOf("687976"), Pale=ColorOf("A1ACA7"), Mint=ColorOf("DFF1E7"),
            Cream=ColorOf("FFFEF8"), Divider=ColorOf("DEE6DF");
        static readonly Style ButtonStyle=(Style)XamlReader.Parse(@"
          <Style TargetType='Button' xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                 xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
            <Setter Property='Cursor' Value='Hand'/>
            <Setter Property='Template'>
              <Setter.Value>
                <ControlTemplate TargetType='Button'>
                  <Grid>
                    <Border Background='{TemplateBinding Background}' CornerRadius='11'/>
                    <Border x:Name='Tint' Background='Transparent' CornerRadius='11'/>
                    <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
                  </Grid>
                  <ControlTemplate.Triggers>
                    <Trigger Property='IsMouseOver' Value='True'>
                      <Setter TargetName='Tint' Property='Background' Value='#192C7966'/>
                    </Trigger>
                    <Trigger Property='IsPressed' Value='True'>
                      <Setter TargetName='Tint' Property='Background' Value='#322C7966'/>
                    </Trigger>
                    <Trigger Property='IsKeyboardFocused' Value='True'>
                      <Setter TargetName='Tint' Property='BorderThickness' Value='1.5'/>
                      <Setter TargetName='Tint' Property='BorderBrush' Value='#7AA595'/>
                    </Trigger>
                    <Trigger Property='IsEnabled' Value='False'>
                      <Setter Property='Opacity' Value='.36'/>
                    </Trigger>
                  </ControlTemplate.Triggers>
                </ControlTemplate>
              </Setter.Value>
            </Setter>
          </Style>");

        readonly Button back,forward;
        readonly UniformGrid cells;
        readonly TextBlock heading=Label("",20,Ink), summary=Label("",15,Ink), detail=Label("",13,Muted);
        readonly Button[] dates=new Button[42];
        readonly TextBlock[] numbers=new TextBlock[42], legends=new TextBlock[42];

        internal MonthPanel(DateTime current,bool readOnly=false)
        {
            Width=354; Height=430;
            weekStart=Lang.Id==5?1:0;
            var typeface=new FontFamily(Lang.Pick(
                "Microsoft YaHei UI, Microsoft YaHei, SimSun","Microsoft JhengHei UI, Microsoft JhengHei, Microsoft YaHei UI",
                "Segoe UI","Yu Gothic UI, Meiryo, Microsoft YaHei UI","Malgun Gothic, Noto Sans KR","Segoe UI"));
            TextElement.SetFontFamily(this,typeface);
            Children.Add(new Border {
                Background=Cream,CornerRadius=new CornerRadius(23),BorderBrush=Brushes.White,
                BorderThickness=new Thickness(1),Effect=new DropShadowEffect {
                    Color=Color.FromRgb(19,46,55),BlurRadius=22,ShadowDepth=5,Opacity=.21,Direction=270 }});
            var panel=new StackPanel { Margin=new Thickness(16,13,16,12) };
            Children.Add(panel);
            var header=new DockPanel { Height=39, Margin=new Thickness(2,0,0,6) };
            panel.Children.Add(header);
            heading.FontFamily=Lang.Id<2 ? new FontFamily(Lang.Id==1 ?
                "Noto Serif TC, PMingLiU, Microsoft JhengHei" : "Noto Serif SC, STSong, SimSun") : typeface;
            heading.FontWeight=FontWeights.SemiBold;
            Button close=Command(Lang.Pick("收起月历","收起月曆","Close calendar","カレンダーを閉じる","달력 닫기","Cerrar calendario"),
                Stroke("M1,1 L12,12 M1,12 L12,1"),delegate {
                if(Dismiss!=null) Dismiss();
            });
            close.Margin=new Thickness(2,0,0,0);
            PinButton=Command(Lang.Pick("在壁纸上显示月历","在桌布上顯示月曆","Show calendar on wallpaper","壁紙に暦を表示","배경에 달력 표시","Mostrar calendario en el fondo"),
                Stroke("M4,2 H14 L12,5 V8 L15,12 H3 L6,8 V5 Z M9,12 V17"),delegate {
                    if(PinChanged!=null) PinChanged();
                });
            Button home=Command(Lang.Pick("回到今天","回到今天","Go to today","今日に戻る","오늘로 이동","Ir a hoy"),
                Label(TodayText,13,Green),delegate { Select(today,true); });
            home.Width=52; home.Height=29; home.Background=Mint;
            back=Command(Lang.Pick("上个月","上個月","Previous month","前の月","이전 달","Mes anterior"),
                Stroke("M7,0 L1,6 7,12"),delegate { Shift(-1); });
            forward=Command(Lang.Pick("下个月","下個月","Next month","次の月","다음 달","Mes siguiente"),
                Stroke("M1,0 L7,6 1,12"),delegate { Shift(1); });
            foreach(Button b in new[]{close,PinButton,forward,home,back})
            {
                DockPanel.SetDock(b,Dock.Right);
                if(!readOnly) header.Children.Add(b);
            }
            Handle=new Border{Background=Brushes.Transparent,Cursor=System.Windows.Input.Cursors.SizeAll,
                ToolTip=Lang.Pick("拖动月份调整位置","拖曳月份調整位置","Drag to position","ドラッグで移動","끌어서 이동","Arrastra para mover"),
                Child=new Viewbox {Child=heading, HorizontalAlignment=HorizontalAlignment.Left,
                StretchDirection=StretchDirection.DownOnly,Margin=new Thickness(0,0,4,0)}};
            header.Children.Add(Handle);
            var week=new UniformGrid { Columns=7,Rows=1,Height=28 };
            for(int i=0;i<7;i++)
            {
                int index=(i+weekStart)%7;
                string title=Lang.Id<2 ? "日一二三四五六"[index].ToString() :
                    Lang.Culture.DateTimeFormat.GetAbbreviatedDayName((DayOfWeek)index).TrimEnd('.');
                week.Children.Add(Label(title,13,index==0||index==6?Red:Muted));
            }
            panel.Children.Add(week);
            cells=new UniformGrid { Columns=7,Rows=6,Height=264 };
            for(int i=0;i<42;i++)
            {
                numbers[i]=Label("",Lang.Id<2?16:18,Ink);
                legends[i]=Label("",11,Muted);
                var pair=new StackPanel();
                pair.Children.Add(numbers[i]);
                if(Lang.Id<2) pair.Children.Add(legends[i]);
                var cell=new Button { Style=ButtonStyle,Content=pair,Margin=new Thickness(2,1,2,1) };
                cell.Click+=delegate { Select((DateTime)cell.Tag,true); };
                cells.Children.Add(cell);
                dates[i]=cell;
            }
            panel.Children.Add(cells);
            panel.Children.Add(new Border { Height=1, Background=Divider, Margin=new Thickness(4,9,4,9) });
            var footer=new Grid { Height=49, Margin=new Thickness(6,0,4,0) };
            var data=new StackPanel { HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Center };
            summary.FontWeight=FontWeights.Medium;
            detail.Margin=new Thickness(0,3,0,0);
            summary.HorizontalAlignment=detail.HorizontalAlignment=HorizontalAlignment.Left;
            data.Children.Add(summary); data.Children.Add(detail);
            footer.Children.Add(Landscape());
            footer.Children.Add(data);
            panel.Children.Add(footer);
            Reset(current);
        }

        static Brush ColorOf(string value)
        {
            var brush=(Brush)new BrushConverter().ConvertFromString("#"+value);
            brush.Freeze();
            return brush;
        }

        static TextBlock Label(string text,double size,Brush brush)
        {
            return new TextBlock {Text=text,FontSize=size,Foreground=brush,HorizontalAlignment=HorizontalAlignment.Center,
                VerticalAlignment=VerticalAlignment.Center};
        }

        static Path Stroke(string path)
        {
            return new Path { Data=Geometry.Parse(path), Stroke=Ink,StrokeThickness=1.6,
                StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round };
        }

        static Button Command(string name,UIElement content,Action run)
        {
            var b=new Button { Style=ButtonStyle, Background=Brushes.Transparent, Content=content,
                               Width=32, Height=32, ToolTip=name };
            AutomationProperties.SetName(b,name);
            b.Click+=delegate { run(); };
            return b;
        }

        static Canvas Landscape()
        {
            var c=new Canvas {Width=82,Height=45,HorizontalAlignment=HorizontalAlignment.Right, IsHitTestVisible=false};
            c.Children.Add(new Ellipse { Width=14, Height=14, Fill=ColorOf("E78763"), Margin=new Thickness(50,4,0,0) });
            c.Children.Add(new Path { Fill=ColorOf("D3E5DA"),Data=Geometry.Parse(
                "M2,30 Q12,29 22,21 T42,20 Q47,24 56,19 T70,23 L82,30Z") });
            c.Children.Add(new Path { Fill=ColorOf("8DB4A8"),Data=Geometry.Parse(
                "M8,30 Q17,25 28,26 Q37,26 47,16 Q52,12 61,21 Q70,30 80,30Z") });
            c.Children.Add(new Path { Fill=ColorOf("568578"),Data=Geometry.Parse(
                "M0,30 Q11,29 21,23 T38,24 Q44,28 63,30Z M18,34 Q46,32 71,34 Q48,36 18,34Z M31,38 Q42,37 50,38 Q39,40 31,38Z") });
            return c;
        }

        internal void Reset(DateTime current)
        {
            today=current.Date;
            if(today.Year<ChineseDates.FirstYear) today=new DateTime(ChineseDates.FirstYear,1,1);
            if(today.Year>ChineseDates.LastYear) today=new DateTime(ChineseDates.LastYear,12,31);
            Select(today,false);
        }

        void Shift(int amount) { Select(Selected.AddMonths(amount),true); }

        void Select(DateTime date,bool notify)
        {
            if(date.Year<ChineseDates.FirstYear || date.Year>ChineseDates.LastYear) return;
            Selected=date;
            heading.Text=CalendarText(date,Lang.Pick("yyyy 年 M 月","yyyy 年 M 月","MMMM yyyy","yyyy年M月","yyyy년 M월","MMMM yyyy"));
            back.IsEnabled=date.Year>ChineseDates.FirstYear || date.Month>1;
            forward.IsEnabled=date.Year<ChineseDates.LastYear || date.Month<12;
            DateTime first=new DateTime(date.Year,date.Month,1);
            int leading=((int)first.DayOfWeek+7-weekStart)%7;
            DateTime start=first.AddDays(-leading);
            cells.Rows=leading+DateTime.DaysInMonth(date.Year,date.Month)>35?6:5;
            for(int i=0;i<dates.Length;i++)
            {
                var b=dates[i];
                b.Visibility=i<cells.Rows*7?Visibility.Visible:Visibility.Collapsed;
                if(b.Visibility==Visibility.Collapsed)
                {
                    AutomationProperties.SetName(b,"");
                    continue;
                }
                DateTime d=start.AddDays(i);
                bool chinese=Lang.Id<2;
                var lunar=chinese ? ChineseDates.Read(d) : new ChineseDates.Info();
                string term=LocalTerm(d);
                bool outside=d.Month!=date.Month, isToday=d==today, chosen=d==date;
                bool festival=chinese && lunar.Festival.Length>0, weekend=d.DayOfWeek==DayOfWeek.Saturday || d.DayOfWeek==DayOfWeek.Sunday;
                b.Tag=d;
                b.IsEnabled=d.Year>=ChineseDates.FirstYear && d.Year<=ChineseDates.LastYear;
                b.Background=isToday?Green:chosen?Mint:Brushes.Transparent;
                numbers[i].Text=d.Day.ToString();
                numbers[i].FontWeight=isToday||chosen?FontWeights.SemiBold:FontWeights.Normal;
                numbers[i].Foreground=isToday?Cream:outside?Pale:weekend||festival?Red:Ink;
                string longDate,note;
                if(chinese)
                {
                    legends[i].Text=Traditional(festival?lunar.Festival:term.Length>0?term:lunar.Short);
                    legends[i].Foreground=isToday?Cream:outside?Pale:festival?Red:term.Length>0?Green:Muted;
                    longDate=d.Month+" 月 "+d.Day+" 日   星期"+"日一二三四五六"[(int)d.DayOfWeek]+(isToday?"   "+TodayText:"");
                    note=Traditional((lunar.Full.Length>0?"农历"+lunar.Full:"")+
                        (festival?"  ·  "+lunar.Festival:"")+(term.Length>0?"  ·  "+term:""));
                }
                else
                {
                    longDate=CalendarText(d,Lang.Pick("d","d","MMMM d, yyyy","yyyy年M月d日","yyyy년 M월 d일","d 'de' MMMM 'de' yyyy"));
                    note=CalendarText(d,"dddd")+(isToday?"  ·  "+TodayText:"");
                }
                AutomationProperties.SetName(b,longDate+" "+note);
                if(chosen)
                {
                    summary.Text=longDate;
                    detail.Text=note;
                }
            }
            if(notify && Preview!=null) Preview(Selected);
        }
    }
}
