using System;
using System.IO;
using System.Globalization;
using System.Text;
using System.Windows.Media.Imaging;
using System.Reflection;
using System.Runtime.InteropServices;

[assembly: AssemblyTitle("猫见四季")]
[assembly: AssemblyDescription("四季动态壁纸、月历与本地音乐")]
[assembly: AssemblyProduct("猫见四季")]
[assembly: AssemblyVersion("1.4.0.0")]
[assembly: ComVisible(false)]

namespace Lakeside
{
    internal enum Scene { Bud, Blossom, Cicada, Maple, Bare, Snow }
    internal enum Mode { Calendar, Manual, Tour }

    internal sealed class Almanac
    {
        internal static readonly string[] Art = { "bud", "spring", "summer", "autumn", "bare", "winter" };
        internal static readonly string[] Names = { "初芽", "春樱", "夏蝉", "秋枫", "落叶", "冬雪" };
        internal static readonly string[] Verses = {
            "风暖枝头，燕归湖上", "花开满树，春水初生", "绿阴深处，一树蝉鸣",
            "夕照染枫，秋水含光", "风吹叶落，远山向晚", "一湖暮色，雪落无声"
        };
        internal static readonly string[] Seals = { "春", "春", "夏", "秋", "秋", "冬" };
        internal const double Interval = 10;
        internal Scene Current { get; private set; }
        internal Mode Display { get; private set; }
        internal double Elapsed { get; private set; }

        // Hemisphere follows the system region/time zone automatically;
        // there is no manual toggle. Northern is the default.
        static bool? systemSouth;
        internal static bool SystemSouth()
        {
            if (systemSouth.HasValue) return systemSouth.Value;
            string region = null;
            try { region = System.Globalization.RegionInfo.CurrentRegion.TwoLetterISORegionName; }
            catch (ArgumentException) { }
            systemSouth = IsSouth(TimeZoneInfo.Local.Id, region);
            return systemSouth.Value;
        }
        internal static bool IsSouth(string tzId, string region)
        {
            switch (tzId)
            {
                case "AUS Eastern Standard Time":
                case "E. Australia Standard Time":
                case "Cen. Australia Standard Time":
                case "AUS Central Standard Time":
                case "W. Australia Standard Time":
                case "Tasmania Standard Time":
                case "New Zealand Standard Time":
                case "Chatham Islands Standard Time":
                case "South Africa Standard Time":
                case "Argentina Standard Time":
                case "Chile Standard Time":
                case "Peru Standard Time":
                case "Uruguay Standard Time":
                case "Paraguay Standard Time":
                case "Bolivia Standard Time":
                case "E. South America Standard Time":
                case "Central Brazilian Standard Time":
                case "SA Eastern Standard Time":
                case "SA Western Standard Time":
                case "Fiji Standard Time":
                case "Tonga Standard Time":
                    return true;
            }
            switch (region)
            {
                case "AU": case "NZ": case "ZA": case "AR": case "CL":
                case "PE": case "UY": case "PY": case "BO": case "FJ": case "TO":
                    return true;
                default:
                    return false;
            }
        }

        // Holiday verse keys (translated in Words.cs); null on ordinary days.
        internal static string HolidayVerse(DateTime d)
        {
            if (d.Month == 12 && d.Day == 24) return "平安夜，湖边灯火暖";
            if (d.Month == 12 && d.Day == 25) return "圣诞雪，猫围红围巾";
            if (d.Month == 1 && d.Day == 1) return "新年始，湖光又一春";
            return null;
        }

        internal static Scene Today(DateTime d, bool south = false)
        {
            switch (south ? (d.Month+5)%12+1 : d.Month)
            {
                case 3: return Scene.Bud;
                case 4: case 5: return Scene.Blossom;
                case 6: case 7: case 8: return Scene.Cicada;
                case 9: case 10: return Scene.Maple;
                case 11: return Scene.Bare;
                default: return Scene.Snow;
            }
        }

        internal void Select(Scene s, Mode mode)
        {
            Current = s;
            Display = mode;
            Elapsed = 0;
        }

        internal void Move(int step)
        {
            Select((Scene)(((int)Current + step + Art.Length) % Art.Length), Mode.Manual);
        }

        internal void Tick(DateTime date, double seconds, bool south = false)
        {
            if (Display == Mode.Calendar) Current = Today(date,south);
            if (Display != Mode.Tour) return;
            Elapsed += seconds;
            if (Elapsed < Interval) return;
            int steps = (int)(Elapsed / Interval);
            Current = (Scene)(((int)Current + steps) % Art.Length);
            Elapsed %= Interval;
        }
    }

    internal sealed class Preferences
    {
        internal bool Clock = true, Sound, Motion = true, Pin, Verse, Eco, WallCalendar, South, Guide;
        internal int MonthX=-1, MonthY=-1;
        internal int Wind=2,Cat=2;
        internal int Volume = 24, Light, Weather, ClockX = -1, ClockY = -1, Language=-1;
        internal Preferences Copy() { return (Preferences)MemberwiseClone(); }
        internal Mode Display = Mode.Calendar;
        internal Scene Picture;

        internal static Preferences Read(string path)
        {
            Preferences p = new Preferences();
            bool hasWind=false,hasCat=false;
            if (path == null) return p;
            try
            {
                foreach (var line in File.ReadAllLines(path))
                {
                    var pair = line.Split('=');
                    if (pair.Length != 2) continue;
                    int n;
                    if (!int.TryParse(pair[1], out n)) continue;
                    switch (pair[0])
                    {
                        case "mode": if (n >= 0 && n <= 2) p.Display = (Mode)n; break;
                        case "picture": if (n >= 0 && n < Almanac.Art.Length) p.Picture = (Scene)n; break;
                        case "clock": p.Clock = n != 0; break;
                        case "motion": p.Motion = n != 0; break;
                        case "sound": p.Sound = n == 1; break;
                        case "volume": p.Volume = Math.Min(100, Math.Max(0, n)); break;
                        case "pin": p.Pin = n == 1; break;
                        case "eco": p.Eco = n == 1; break;
                        case "south": p.South = n == 1; break;
                        case "cat": if(n>=0 && n<=3) { p.Cat=n; hasCat=true; } break;
                        case "wind": if(n>=0 && n<=3) { p.Wind=n; hasWind=true; } break;
                        case "verse": p.Verse = n == 1; break;
                        case "light": if(n>=0 && n<=4) p.Light=n; break;
                        case "weather": if(n>=0 && n<=4) p.Weather=n; break;
                        case "language": if(n>=-1 && n<Lang.Names.Length) p.Language=n; break;
                        case "clockX": if(n>=0 && n<=1000) p.ClockX=n; break;
                        case "clockY": if(n>=0 && n<=1000) p.ClockY=n; break;
                        case "monthX": if(n>=0 && n<=1000) p.MonthX=n; break;
                        case "monthY": if(n>=0 && n<=1000) p.MonthY=n; break;
                        case "wallCalendar": p.WallCalendar=n==1; break;
                        case "guide": p.Guide=n==1; break;
                    }
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            if(!hasCat && !p.Motion) p.Cat=1;
            if(!hasWind && !p.Motion) p.Wind=0;
            return p;
        }

        internal void Save(string path)
        {
            if (path == null) return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllLines(path, new[] {
                    "mode=" + (int)Display, "picture=" + (int)Picture, "clock=" + Convert.ToInt32(Clock),
                    "motion=" + Convert.ToInt32(Motion), "sound=" + Convert.ToInt32(Sound),
                    "south=" + Convert.ToInt32(South),
                    "wind=" + Wind, "cat=" + Cat,
                    "volume=" + Volume, "pin=" + Convert.ToInt32(Pin),
                    "language=" + Language, "light=" + Light, "weather=" + Weather, "eco=" + Convert.ToInt32(Eco),
                    "verse=" + Convert.ToInt32(Verse), "clockX=" + ClockX, "clockY=" + ClockY,
                    "monthX=" + MonthX, "monthY=" + MonthY, "wallCalendar=" + Convert.ToInt32(WallCalendar),
                    "guide=" + Convert.ToInt32(Guide) });
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    internal static class MediaFiles
    {
        internal static Stream Open(string name)
        {
            return typeof(MediaFiles).Assembly.GetManifestResourceStream(name);
        }

        // Do not hold six decoded images per monitor. Live views keep their current pair alive.
        static readonly WeakReference[] Images = new WeakReference[6];
        internal static BitmapSource Picture(Scene scene)
        {
            var slot=Images[(int)scene];
            var cached=slot==null?null:slot.Target as BitmapSource;
            if(cached!=null) return cached;
            using (Stream input = Open(Almanac.Art[(int)scene] + ".png"))
            {
                var source = new BitmapImage();
                source.BeginInit();
                source.CacheOption = BitmapCacheOption.OnLoad;
                source.StreamSource = input;
                source.EndInit();
                source.Freeze();
                Images[(int)scene]=new WeakReference(source);
                return source;
            }
        }
    }
}
