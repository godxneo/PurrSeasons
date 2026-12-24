using System;
using System.Windows;
using System.Windows.Media;
using B=Lakeside.Brushwork;

namespace Lakeside
{
    // Local clock, no geolocation. Painted light is independent of the moving particle layer.
    internal sealed class Atmosphere : FrameworkElement
    {
        readonly Brush dawn=Wash("46418BB3","2FFFFDE0","50FFD0A2","0ABEF0EE","341F6A6C");
        readonly Brush dusk=Wash("84594D87","529D5777","5CFF9E61","3CEA7048","7B462F5A");
        readonly Brush night=Wash("E8071536","D00D2855","B8143974","B2072447","DB08183A");
        readonly Brush clouds=Wash("5A385465","46648794","5E92AFBD","5247687E","49476775");
        readonly Brush fog=Wash("1292ABA9","03FFFFFF","3CF1F6F0","4FDCF1EF","07607978");
        readonly Brush moon=B.Ink("FFFFEC"), lantern=B.Ink("FFCD77"), star=B.Ink("EFFBFF");
        readonly Brush halo=Bloom("D9FFF4C1"), cold=Bloom("91BCDFFC"), warm=Bloom("B9FF9147");
        readonly Brush haze=Bloom("8CF8F9F1");
        double shading=-1;
        int weather;
        Scene picture;
        internal double Night {get;private set;}

        static Brush Wash(params string[] colors)
        {
            var brush=new LinearGradientBrush { StartPoint=new Point(.5,0), EndPoint=new Point(.5,1) };
            double[] stops={0,.35,.60,.755,1};
            for(int i=0;i<colors.Length;i++) brush.GradientStops.Add(new GradientStop(B.Ink(colors[i]).Color,stops[i]));
            brush.Freeze(); return brush;
        }
        static Brush Bloom(string color)
        {
            var c=B.Ink(color).Color;
            var glow=new RadialGradientBrush(c,Color.FromArgb(0,c.R,c.G,c.B));
            glow.Freeze();
            return glow;
        }

        internal static double Hour(DateTime when, int light)
        {
            return light==0?when.Hour+when.Minute/60.0:new[]{0,6.6,12,18.1,23}[light];
        }

        internal static int Weather(DateTime when,Scene scene,int preset)
        {
            if(preset>0) return preset;
            if(scene==Scene.Snow) return 4;
            string term=MonthPanel.Term(when);
            if(term=="清明" || term=="谷雨" || term=="雨水") return 2;
            if(term=="白露" || term=="寒露") return 3;
            return 1;
        }

        static double Smooth(double x)
        {
            x=Math.Min(1,Math.Max(0,x));
            return x*x*(3-2*x);
        }

        internal void Set(DateTime date,Scene scene,Preferences p,Breeze air)
        {
            double hour=Hour(date,p.Light);
            picture=scene;
            DateTime seasonalDate=Almanac.SystemSouth()?date.AddMonths(date.Month>6?-6:6):date;
            weather=Weather(seasonalDate,scene,p.Weather);
            Night=1-Smooth((hour-4.8)/1.55)+Smooth((hour-18.2)/1.65);
            shading=hour;
            air.Dark=Night;
            air.Weather=weather;
            air.Eco=p.Eco;
            air.InvalidateVisual();
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext d)
        {
            if(shading<0) return;
            var screen=new Rect(0,0,1280,720);
            var sun=picture==Scene.Snow ? new Point(528,394) : new Point(529,407);
            bool morning=shading<12;
            double warmth=morning?1-Smooth((shading-6.8)/2.3):Smooth((shading-16.3)/1.8);
            if(warmth>.001 && Night<1)
            {
                d.PushOpacity(warmth*(1-Night));
                d.DrawRectangle(morning?dawn:dusk,null,screen);
                d.DrawEllipse(morning?halo:warm,null,sun,243,171);
                d.Pop();
            }
            if(weather==2 || weather==3)
            {
                d.DrawRectangle(weather==2?clouds:fog,null,screen);
                if(weather==3)
                {
                    d.DrawEllipse(haze,null,new Point(217,480),607,47);
                    d.DrawEllipse(haze,null,new Point(495,514),367,30);
                }
            }
            if(Night<.001) return;
            d.PushOpacity(Night);
            d.DrawRectangle(night,null,screen);
            if(weather!=2)
            {
                var rng=new Random(628);
                for(int i=0;i<112;i++)
                {
                    double x=465*rng.NextDouble(), y=370*rng.NextDouble();
                    if(x>365 && y>183 || (x>420 && y<125)) continue;
                    double r=.26+Math.Pow(rng.NextDouble(),5)*1.35;
                    var point=new Point(x,y);
                    if(r>1.27)
                    {
                        d.DrawEllipse(cold,null,point,7,7);
                        d.DrawEllipse(star,null,point,.64,4);
                        d.DrawEllipse(star,null,point,3.5,.6);
                    }
                    d.DrawEllipse(star,null,point,r,r);
                }
                double radius=picture==Scene.Snow?24:15;
                d.DrawEllipse(cold,null,sun,133,122);
                d.DrawEllipse(halo,null,sun,54,54);
                d.DrawEllipse(moon,null,sun,radius,radius);
                d.DrawEllipse(cold,null,new Point(528,582),94,72);
            }
            int[] lights={651,495, 660,495, 675,495, 687,495, 698,495, 853,474, 860,474, 870,473,
                898,470, 907,471, 927,472, 1212,464, 1230,460, 1243,459, 1255,459};
            for(int i=0;i<lights.Length;i+=2)
            {
                var light=new Point(lights[i],lights[i+1]);
                d.DrawEllipse(warm,null,light,12,12);
                d.DrawEllipse(lantern,null,light,1.8,3.2);
                if(i<10) d.DrawEllipse(warm,null,new Point(light.X,550),3.1,25);
            }
            d.Pop();
        }
    }
}
