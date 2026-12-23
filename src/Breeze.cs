using System;
using System.Windows;
using System.Windows.Media;
using B = Lakeside.Brushwork;

namespace Lakeside
{
    // World coordinates match the common 1280 x 720 illustration frame.
    internal sealed class Breeze : FrameworkElement
    {
        const double Tau = 2 * Math.PI;
        readonly double[,] seeds = new double[220,7];
        readonly Brush[] pink = {B.Ink("FFDADA"),B.Ink("FFA4B3"),B.Ink("FFEAE2"), B.Ink("F990A9")};
        readonly Brush[] red = {B.Ink("D33912"), B.Ink("FF6F1D"), B.Ink("AB2714"), B.Ink("E94826")};
        readonly Brush[] ochre = {B.Ink("AD5019"), B.Ink("E59724"), B.Ink("9C4025"), B.Ink("E65E2B")};
        readonly Brush[] snow = {B.Ink("90ECEEFF"),B.Ink("B8F7F9FF"),B.Ink("EBFFFCFA"),B.Ink("FFFFFF")};
        readonly Pen under = B.Line(B.Ink("99B03919"),.95), edge = B.Line(B.Ink("BEE57B8B"),.65);
        readonly Pen wake = B.Line(B.Ink("ADFFFDE3"),1.1), white = B.Line(B.Ink("DEFFFFFF"),1.2);
        readonly Brush gleam = B.Ink("FFFADF"), jade = B.Ink("E7FF96");
        readonly Brush dark = B.Ink("273748"), feather = B.Ink("394555"), rust = B.Ink("B96840");
        readonly Brush shell = B.Ink("4F392B"), wing = B.Ink("7AE8D892"), green = B.Ink("AAAFD96F");
        readonly Pen wire = B.Line(B.Ink("805B432A"),.85);
        readonly Geometry cicadaWing = B.Shape("M2,-5 C12,-7 13,15 8,19 C3,17 1,1 2,-5");
        readonly Geometry lattice = B.Shape("M2,-4 Q8,4 8,18 M5,1 L9,0 M6,6 L10,7 M4,9 L7,6 M6,11 L9,13");
        readonly Geometry swallow = B.Shape("M-13,-2 Q-7,-4 -4,-4 Q0,-7 5,-3 L10,-1 16,-3 11,0 15,4 8,2 Q1,5 -6,1 L-8,-1Z");
        readonly Geometry sail = B.Shape("M-4,0 Q0,-12 19,-17 Q8,-11 4,1 Z");
        readonly Geometry heart = B.Shape("M0,8 C-18,-3 -7,-13 0,-5 C7,-13 18,-3 0,8");
        readonly Brush love = B.Ink("E3565E");
        readonly RadialGradientBrush glow = Glow();
        internal Scene Picture;
        internal double Time;
        internal int Weather;
        internal bool Eco;
        internal double Dark;
        readonly Pen rain=B.Line(B.Ink("7CDCF4FF"),1.0);
        readonly Brush mist=B.Ink("46F4F9FF");
        double touched = -100;
        Point tap;
        internal Func<Point,bool> Pet;
        bool petting;

        static RadialGradientBrush Glow()
        {
            var g = new RadialGradientBrush(B.Ink("BFF8FFD3").Color, B.Ink("00FFFDC5").Color);
            g.Freeze();
            return g;
        }

        internal Breeze()
        {
            var rnd = new Random(7795);
            for(int i=0;i<seeds.GetLength(0);i++)
                for(int n=0;n<7;n++) seeds[i,n] = rnd.NextDouble();
            IsHitTestVisible = false;
        }

        internal void Touch(Point p)
        {
            touched = Time;
            tap = p;
            petting=Pet!=null && Pet(p);
        }

        static double Frac(double a) { return a - Math.Floor(a); }
        static double Fade(double a) { return Math.Min(1,Math.Max(0,a)); }

        // Use a single matrix for projected rotation around two axes and translation.
        static void Pose(DrawingContext d,double x,double y,double scale,double tilt,double turn)
        {
            double c=scale*Math.Cos(turn), s=scale*Math.Sin(turn);
            d.PushTransform(new MatrixTransform(c,s,-s*tilt,c*tilt,x,y));
        }

        protected override void OnRender(DrawingContext d)
        {
            Reflections(d);
            switch(Picture)
            {
                case Scene.Blossom: Fall(d,58); if(Dark<.45) Birds(d); else Fireflies(d,31); break;
                case Scene.Bud: Fireflies(d,23); if(Dark<.45) Birds(d); break;
                case Scene.Cicada: Cicada(d,1095,434,1.18,.58); Fireflies(d,44); break;
                case Scene.Maple: Fall(d,26); break;
                case Scene.Bare: Fall(d,13); break;
            }
            if(Weather==4) Snowfall(d);
            else if(Weather==2)
            {
                for(int i=0;i<(Eco?56:151);i++)
                {
                    double x=Frac(seeds[i,0]-.053*Time)*1300-10;
                    double y=Frac(seeds[i,1]+Time*(.44+.37*seeds[i,3]))*750-24;
                    double length=5+seeds[i,2]*16;
                    d.DrawLine(rain,new Point(x,y),new Point(x-.17*length,y+length));
                }
            }
            else if(Weather==3)
            {
                for(int i=0;i<6;i++)
                {
                    double x=seeds[i,4]*621+110*Math.Sin(Time*.102+i*2);
                    d.DrawEllipse(mist,null,new Point(x,510+seeds[i,0]*25),120+seeds[i,2]*91,1.2+seeds[i,3]*3);
                }
            }
            if(Time-touched < 3.5) Respond(d,Time-touched);
        }

        void Reflections(DrawingContext d)
        {
            for(int i=0;i<(Eco?23:60);i++)
            {
                double a=seeds[i,4]*Tau+Time*(1.5+seeds[i,2]);
                double y=521+seeds[i,1]*110, x=526+(seeds[i,0]-.5)*(82+(y-521)*.7);
                if (i%4==0) x=seeds[i,0]*420;
                if(y>607 && x>548) continue;
                double v=Math.Pow(.5+.5*Math.Sin(a),3);
                double w=(2+seeds[i,2]*12)*v;
                d.DrawEllipse(gleam,null,new Point(x+Math.Cos(a)*3,y+Math.Sin(a)*.65),w,1.1*v);
                if (i%7==0 && v>.65) d.DrawEllipse(gleam,null,new Point(x+Math.Cos(a)*3,y+Math.Sin(a)*.65),.9*v,17*(v-.65));
            }
            for(int i=0;i<5;i++)
            {
                double f=Frac(Time*.21+seeds[i,0]), x=57+seeds[i,1]*411, y=539+seeds[i,2]*100;
                d.PushOpacity(.58*Math.Sin(f*Math.PI));
                d.DrawEllipse(null,wake,new Point(x,y),3+f*41,1+f*4);
                d.Pop();
            }
        }

        void Snowfall(DrawingContext d)
        {
            for(int i=0;i<(Eco?82:210);i++)
            {
                double z=seeds[i,0], rate=20+z*z*58;
                double f=Frac(seeds[i,1]+rate*Time/745);
                double y=f*745-12;
                double x=Frac(seeds[i,2]-Time*(.006+.012*z)+.015*Math.Sin(Time*.79+5*seeds[i,3])
                    +.006*Math.Cos(f*19+seeds[i,4]*Tau))*1310-15;
                double r=.6+z*z*2.7;
                if(z>.95) d.DrawEllipse(glow,null,new Point(x,y),r*2.9,r*2.9);
                d.DrawEllipse(snow[i%4],null,new Point(x,y),r,r);
            }
        }

        void Fall(DrawingContext d,int count)
        {
            bool petal=Picture==Scene.Blossom;
            if(Eco) count=count*2/3;
            for(int i=0;i<count;i++)
            {
                double z=seeds[i,0];
                double f=Frac(seeds[i,1]+Time*(.043+.054*z));
                double a=seeds[i,3]*Tau+f*(15+seeds[i,6]*8);
                double y0=i%3==0 ? -24 : 95+245*seeds[i,5];
                double x=415+seeds[i,2]*948 - f*(288+410*seeds[i,4]) + Math.Sin(a)*36;
                double y=y0+(745-y0)*f+13*Math.Cos(a*1.15);
                double r=petal ? .37+.74*z : .29+.59*z;
                double angle=Math.Sin(a)*1.04+f*5+seeds[i,2]*Tau;
                d.PushOpacity(Fade(f*10)*Fade((1-f)*13)*(.64+.36*z));
                Pose(d,x,y,r,.18+.82*Math.Abs(Math.Cos(a*.72)),angle);
                if(petal)
                {
                    d.DrawGeometry(pink[i%4],edge,B.Petal);
                    d.DrawEllipse(gleam,null,new Point(-2,-2),.8,1.8);
                }
                else
                {
                    d.DrawGeometry(Picture==Scene.Maple ? red[i%4] : ochre[i%4],null,B.Maple);
                    d.DrawGeometry(null,under,B.Veins);
                }
                d.Pop();
                d.Pop();
            }
        }

        void Birds(DrawingContext d)
        {
            // Gliding swallows alternate flaps with a glide on a rising arc across the water.
            double t=(Time+4.4)%19;
            for(int i=0;i<4;i++)
            {
                double u=(t-i*.49)/10.8;
                if(u<0 || u>1) continue;
                double x=960-1030*u+26*Math.Cos(i*2);
                double y=429-18*u+27*Math.Sin(5*u+i*.95)-i*9;
                double flap=Math.Sin(19*t+3*i)*(.6+.37*Math.Sin(3*t+i));
                double r=(.41+.48*u)*(1-.124*i);
                d.PushOpacity(Fade(u*6)*.96);
                Pose(d,x,y,r,1,.17*Math.Sin(5*u+i*.95));
                Pose(d,-1,0,.97,.42+.62*flap,-.31);
                d.DrawGeometry(feather,null,sail);
                d.Pop();
                d.DrawGeometry(dark,null,swallow);
                d.DrawEllipse(rust,null,new Point(-5,0),2,1.3);
                Pose(d,0,0,1.2,.48+.82*flap,.04);
                d.DrawGeometry(dark,null,sail);
                d.Pop();
                d.Pop();
                d.Pop();
            }
        }

        void Cicada(DrawingContext d,double x,double y,double scale,double angle)
        {
            Pose(d,x,y,scale,1,angle);
            d.DrawEllipse(shell,null,new Point(0,1),5,13);
            d.DrawEllipse(dark,null,new Point(0,-6),6,6);
            for(int side=-1;side<=1;side+=2)
            {
                d.PushTransform(new ScaleTransform(side,1));
                d.DrawEllipse(dark,null,new Point(4,-10),2.3,2.2);
                d.DrawEllipse(gleam,null,new Point(4,-11),.8,.6);
                d.DrawLine(wire,new Point(3,-6),new Point(10,-10));
                d.DrawLine(wire,new Point(3,-3),new Point(10,-2));
                d.DrawLine(wire,new Point(5,0),new Point(13,8));
                d.PushTransform(new RotateTransform(4*Math.Sin(Time*38)*Math.Max(0,Math.Sin(Time*2)),2,-5));
                d.DrawGeometry(wing,wire,cicadaWing);
                d.DrawGeometry(null,wire,lattice);
                d.Pop();
                d.Pop();
            }
            d.Pop();
        }

        void Fireflies(DrawingContext d,int count)
        {
            for(int i=0;i<count;i++)
            {
                double a=Time*(.56+seeds[i,2]) + Tau*seeds[i,0];
                double x=341+seeds[i,4]*929+19*Math.Sin(a*.63);
                double y=254+seeds[i,1]*442+26*Math.Cos(a*.48);
                double r=.5+.5*Math.Cos(2*a);
                if(r<.06) continue;
                d.DrawEllipse(glow,null,new Point(x,y),r*11,r*11);
                d.DrawEllipse(i%3==0?jade:gleam,null,new Point(x,y),r*2.4,r*2.4);
            }
        }

        void Respond(DrawingContext d, double age)
        {
            if(petting)
            {
                for(int i=0;i<3;i++)
                {
                    double f=(age-i*.24)/1.55;
                    if(f<0 || f>=1) continue;
                    d.PushOpacity(Fade(4*(1-f)));
                    Pose(d,tap.X+18*Math.Sin(f*4+i*2),tap.Y-36-f*65,.55+f*.48,1,.25*Math.Cos(f*5));
                    d.DrawGeometry(love,white,heart);
                    d.Pop(); d.Pop();
                }
            }
            else if(tap.Y>518 && tap.X<Math.Min(824,330+(720-tap.Y)*3))
            {
                for(int i=0;i<3;i++)
                {
                    double f=(age-i*.29)/2.7;
                    if(f<0 || f>=1) continue;
                    d.PushOpacity((1-f)*.86);
                    d.DrawEllipse(null,white,tap,4+94*f,1+12*f);
                    d.Pop();
                }
            }
            else
            {
                for(int i=0;i<18;i++)
                {
                    double v=seeds[i,2];
                    d.PushOpacity(Fade(age*7)*Fade((3.4-age)*.66));
                    double x=tap.X+(v-.57)*126*Math.Sqrt(age)-age*20, y=tap.Y-88*age*seeds[i,3]+44*age*age;
                    Pose(d,x,y,.35+seeds[i,0]*.47,.6+.4*Math.Cos(age*3+i),i+age*2);
                    if(Picture==Scene.Blossom) d.DrawGeometry(pink[i%4],edge,B.Petal);
                    else if(Picture==Scene.Snow) d.DrawEllipse(snow[i%4],null,new Point(),5,5);
                    else if(Picture==Scene.Bud || Picture==Scene.Cicada) d.DrawGeometry(green,null,B.Leaf);
                    else d.DrawGeometry(red[i%4],null,B.Maple);
                    d.Pop(); d.Pop();
                }
            }
        }
    }
}
