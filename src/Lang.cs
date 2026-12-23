using System;
using System.Globalization;
namespace Lakeside
{
    internal static class Lang
    {
        internal static readonly string[] Names={"简体中文","繁體中文","English","日本語","한국어","Español"};
        internal static readonly string[] Tags={"zh-CN","zh-TW","en-US","ja-JP","ko-KR","es-ES"};
        internal static int Id { get; private set; }
        internal static CultureInfo Culture { get { return CultureInfo.GetCultureInfo(Tags[Id]); } }
        internal static bool Chinese { get { return Id<2; } }
        internal static int Detect(CultureInfo culture)
        {
            string code=culture.TwoLetterISOLanguageName;
            if(code=="zh")
            {
                var tag=culture.Name.ToLowerInvariant();
                return tag.Contains("hant") || tag.EndsWith("-tw") || tag.EndsWith("-hk") || tag.EndsWith("-mo")?1:0;
            }
            if(code=="ja") return 3;
            if(code=="ko") return 4;
            if(code=="es") return 5;
            return 2;
        }

        internal static void Use(int choice)
        {
            Id=choice>=0 && choice<Names.Length?choice:Detect(CultureInfo.CurrentUICulture);
        }

        internal static string Pick(string zh,string tw,string en,string ja,string ko,string es)
        {
            switch(Id)
            {
                case 1: return tw;
                case 2: return en;
                case 3: return ja;
                case 4: return ko;
                case 5: return es;
                default: return zh;
            }
        }
    }
}
