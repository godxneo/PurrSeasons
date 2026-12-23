using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
#if MONTH_TEST
using System.IO;
using System.Windows.Media.Imaging;
#endif

namespace Lakeside
{
    internal static class MonthChecks
    {
        static int passed;
        static void Check(bool ok,string message)
        {
            if(!ok) throw new InvalidOperationException("Calendar: "+message);
            passed++;
        }

        // Hong Kong Observatory's Gregorian/lunar conversion tables, UTC+8
        // https://www.hko.gov.hk/tc/gts/time/conversion.htm
        static void Year(int year,int[] days)
        {
            const string names="小寒大寒立春雨水惊蛰春分清明谷雨立夏小满芒种夏至小暑大暑立秋处暑白露秋分寒露霜降立冬小雪大雪冬至";
            int count=0;
            for(DateTime date=new DateTime(year,1,1);date.Year==year;date=date.AddDays(1))
            {
                string term=MonthPanel.Term(date);
                if(term.Length==0) continue;
                Check(count<24 && date.Month==1+count/2 && date.Day==days[count] && names.Substring(count*2,2)==term,
                    date.ToString("yyyy-MM-dd")+" "+term);
                count++;
            }
            Check(count==24,"number of solar terms");
        }

        static Button Find(DependencyObject parent,string name)
        {
            var button=parent as Button;
            if(button!=null && AutomationProperties.GetName(button).StartsWith(name)) return button;
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(parent);i++)
            {
                var child=Find(VisualTreeHelper.GetChild(parent,i),name);
                if(child!=null) return child;
            }
            return null;
        }

        static void Click(MonthPanel panel,string name)
        {
            var b=Find(panel,name);
            Check(b!=null && b.IsEnabled,"button "+name);
            b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }

        internal static int Run()
        {
            passed=0;
            int previous=Lang.Id;
            Lang.Use(0);
            Year(2024,new[]{6,20,4,19,5,20,4,19,5,20,5,21,6,22,7,22,7,22,8,23,7,22,6,21});
            Year(2025,new[]{5,20,3,18,5,20,4,20,5,21,5,21,7,22,7,23,7,23,8,23,7,22,7,21});
            Year(2026,new[]{5,20,4,18,5,20,5,20,5,21,5,21,7,23,7,23,7,23,8,23,7,22,7,22});
            Year(2027,new[]{5,20,4,19,6,21,5,20,6,21,6,21,7,23,8,23,8,23,8,23,7,22,7,22});
            Year(2028,new[]{6,20,4,19,5,20,4,19,5,20,5,21,6,22,7,22,7,22,8,23,7,22,6,21});
            Check(MonthPanel.LunarLabel(new DateTime(2026,12,21))=="冬月十三","lunar date");
            Check(MonthPanel.LunarLabel(new DateTime(2025,7,25))=="闰六月初一","leap month");
            Check(ChineseDates.Read(new DateTime(2026,2,16)).Festival=="除夕","lunar new year's eve");
            Check(ChineseDates.Read(new DateTime(2026,2,17)).Festival=="春节","spring festival");
            Check(ChineseDates.Read(new DateTime(2025,10,6)).Festival=="中秋节","mid-autumn after leap month");
            Check(MonthPanel.Term(new DateTime(2026,2,18,23,59,0))=="雨水","midnight");
            Check(MonthPanel.Term(new DateTime(2026,6,5))=="芒种","midnight in summer");
            Check(MonthPanel.LunarLabel(DateTime.MinValue)=="" && MonthPanel.Term(DateTime.MaxValue)=="","bounds");
            var now=new DateTime(2026,12,21,19,30,0);
            var panel=new MonthPanel(now);
            int previews=0;
            DateTime selected=now;
            bool dismissed=false;
            panel.Preview+=delegate(DateTime date) { previews++; selected=date; };
            panel.Dismiss+=delegate { dismissed=true; };
            panel.Reset(now);
            Check(panel.Selected==now.Date && previews==0,"reset silent");
            Click(panel,"下个月");
            Check(selected==new DateTime(2027,1,21),"year boundary");
            Click(panel,"上个月");
            Check(selected==now.Date,"previous month");
            Click(panel,"12 月 22 日");
            Check(selected==new DateTime(2026,12,22),"choose date");
            Click(panel,"回到今天");
            Check(selected==now.Date && previews==4,"today");
            Click(panel,"收起月历");
            Check(dismissed && previews==4,"dismiss");
            panel.Reset(new DateTime(2024,1,31));
            Click(panel,"下个月");
            Check(selected==new DateTime(2024,2,29),"leap day");
            panel.Reset(new DateTime(1901,1,1));
            Check(!Find(panel,"上个月").IsEnabled,"lower bound");
            panel.Reset(new DateTime(2100,12,31));
            Check(!Find(panel,"下个月").IsEnabled,"upper bound");
            var rainy=new DateTime(2026,3,5);
            var leap=new DateTime(2025,7,25);
            for(int id=0;id<6;id++)
            {
                Lang.Use(id);
                Check(MonthPanel.Term(rainy)=="惊蛰","weather term "+id);
                Check(MonthPanel.LocalTerm(rainy)==Lang.Pick("惊蛰","驚蟄","","","",""),"local term "+id);
                Check(MonthPanel.LunarLabel(leap)==Lang.Pick("闰六月初一","閏六月初一","","","",""),"local lunar "+id);
                panel=new MonthPanel(new DateTime(2026,9,30));
                Click(panel,Lang.Pick("下个月","下個月","Next month","次の月","다음 달","Mes siguiente"));
                Check(panel.Selected==new DateTime(2026,10,30),"local next "+id);
                Click(panel,Lang.Pick("回到今天","回到今天","Go to today","今日に戻る","오늘로 이동","Ir a hoy"));
                Check(panel.Selected==new DateTime(2026,9,30),"local today "+id);
            }
            Lang.Use(previous);
            return passed;
        }

#if MONTH_TEST
        [STAThread]
        static void Main()
        {
            Console.WriteLine("Passed {0} calendar checks",Run());
            for(int id=0;id<6;id++)
            foreach(var date in new[] { new DateTime(2026,9,30),new DateTime(2026,5,31),new DateTime(2025,7,25) })
            {
                Lang.Use(id);
                var panel=new MonthPanel(date);
                var host=new Grid {Width=404,Height=480, Background=new SolidColorBrush(Color.FromRgb(155,194,194))};
                host.Children.Add(panel);
                host.Measure(new Size(404,480));
                host.Arrange(new Rect(0,0,404,480));
                host.UpdateLayout();
                var image=new RenderTargetBitmap(404,480,96,96,PixelFormats.Pbgra32);
                image.Render(host);
                var encoder=new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(image));
                using(var file=File.Create("build/month-test/"+id+"-"+date.Month+".png")) encoder.Save(file);
            }
        }
#endif
    }
}
