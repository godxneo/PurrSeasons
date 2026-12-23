using System;
using System.IO;
using System.IO.Compression;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using B=Lakeside.Brushwork;

namespace Lakeside
{
    // One seekable animation shared by the control window and all wallpaper surfaces.
    internal sealed class Companion : FrameworkElement
    {
        const int Fps=24;
        const double XScale=1280.0/1671, YScale=720.0/941;
        sealed class Pose
        {
            internal int W,H,Offset,Size;
            internal double X,Y,CenterX,CenterY,TargetX,TargetY;
            internal WeakReference Cache;
        }
        static readonly Pose[] poses;
        static readonly Stream data;
        static readonly byte[] indices;
        static readonly BitmapPalette colors;
        static readonly Brush[] objects={B.Ink("C4F660"),B.Ink("FFABC7"),B.Ink("FFE387"),B.Ink("F04914"),B.Ink("CD592C"),Brushes.White};
        static readonly Pen ice=B.Line(Brushes.White,1.95),glint=B.Line(B.Ink("FFF3B1"),1.08),border=B.Line(B.Ink("983E160B"),.85);
        static readonly Brush light=B.Ink("57FFF799");
        static readonly Geometry butterfly=B.Shape("M0 0 C-22 -20 -16 14 0 5 C16 14 22 -20 0 0Z");
        static Companion()
        {
            data=MediaFiles.Open("companion.bin");
            var input=new BinaryReader(data);
            poses=new Pose[input.ReadInt32()];
            int size=0;
            for(int i=0;i<poses.Length;i++)
            {
                int x=input.ReadInt32(), y=input.ReadInt32();
                var p=new Pose{ W=input.ReadInt32(),H=input.ReadInt32() };
                p.CenterX=input.ReadSingle();p.CenterY=input.ReadSingle()-15;
                p.X=p.CenterX+x/1.5;p.Y=p.CenterY+y/1.5;
                p.TargetX=input.ReadSingle();p.TargetY=input.ReadSingle()-15;
                p.Size=input.ReadInt32();p.Offset=(int)data.Position;
                data.Position+=p.Size;
                poses[i]=p;
                size=Math.Max(size,p.W*p.H);
            }
            indices=new byte[size];
            var palette=new Color[256];
            for(int i=0;i<32;i++)
            {
                palette[i]=Color.FromArgb((byte)(i*8),71,42,55);
                palette[i+32]=Color.FromArgb((byte)(i*8),255,241,213);
            }
            for(int i=64;i<256;i++)
            {
                int l=(i-64)*255/191;
                double shade=Math.Min(1,(255-l)/54.0);
                palette[i]=Color.FromRgb((byte)Math.Min(255,l+shade*32),(byte)Math.Max(0,l-shade*5),(byte)Math.Max(0,l-9-shade*15));
            }
            colors=new BitmapPalette(palette);
        }
        static BitmapSource Decode(Pose p)
        {
            // WPF views are on the same dispatcher. Only retain frames being displayed.
            lock(data)
            {
                var hit=p.Cache==null?null:p.Cache.Target as BitmapSource;
                if(hit!=null)return hit;
                data.Position=p.Offset;
                using(var stream=new DeflateStream(data,CompressionMode.Decompress,true))
                {
                    int used=0,bytes=p.W*p.H;
                    while(used<bytes)
                    {
                        int n=stream.Read(indices,used,bytes-used);
                        if(n==0)throw new InvalidDataException("Incomplete pose");
                        used+=n;
                    }
                }
                var image=BitmapSource.Create(p.W,p.H,96,96,PixelFormats.Indexed8,colors,indices,p.W);
                image.Freeze();p.Cache=new WeakReference(image);
                return image;
            }
        }
        // Test/build tools use the very same poses as the shipped application.
        internal static BitmapSource Frame(int n,out Point at,out Point anchor)
        {
            var p=poses[n];
            at=new Point(p.X,p.Y);anchor=new Point(p.CenterX,p.CenterY);
            return Decode(p);
        }
        internal Companion(){IsHitTestVisible=false;}
        internal int Index {get;private set;}
        internal int Mode {get;private set;}
        internal Scene Season {get;private set;}
        double elapsed,rest;
        internal void Set(Scene scene,int mode)
        {
            if(Mode!=mode) { elapsed=rest=0; Index=0; }
            Mode=mode;Season=scene;
            Visibility=mode==0?Visibility.Collapsed:Visibility.Visible;
            InvalidateVisual();
        }
        internal Point Center {
            get { var p=poses[Index]; return new Point(p.CenterX*XScale,(p.CenterY-55)*YScale); }
        }
        internal bool Touch(Point pt)
        {
            var p=poses[Index];
            if(Mode==0 || !new Rect(p.X*XScale,p.Y*YScale,p.W*XScale/1.5,p.H*YScale/1.5).Contains(pt))return false;
            if(rest>0){rest=0;elapsed=0;}
            return true;
        }
        internal void Advance(double delta)
        {
            if(Mode<2)return;
            if(rest>0)rest=Math.Max(0,rest-delta);
            else elapsed+=delta;
            if(elapsed>=25)
            {
                elapsed%=25;
                if(Mode==2)rest=45;
            }
            int n=rest>0?(int)(Math.Min(.76,rest%7)*Fps):(int)(elapsed*Fps);
            if(n==Index)return;
            Index=n; InvalidateVisual();
        }
        protected override void OnRender(DrawingContext dc)
        {
            var p=poses[Index];
            dc.PushTransform(new ScaleTransform(XScale,YScale));
            dc.DrawImage(Decode(p),new Rect(p.X,p.Y,p.W/1.5,p.H/1.5));
            double t=Index/(double)Fps;
            if(t>.62 && t<14.6)Target(dc,p,t);
            dc.Pop();
        }
        void Target(DrawingContext dc,Pose p,double t)
        {
            bool autumn=Season==Scene.Maple||Season==Scene.Bare;
            dc.PushOpacity(Math.Min(1,Math.Min((t-.62)*3,(14.6-t)*.68)));
            dc.PushTransform(new TranslateTransform(p.TargetX,p.TargetY));
            double a=t-.64;
            var color=objects[(int)Season];
            if(Season==Scene.Cicada)
            {
                dc.DrawEllipse(light,null,new Point(),13,13);
                dc.DrawEllipse(color,null,new Point(),5,5);
            }
            else if(Season==Scene.Snow)
            {
                dc.PushTransform(new RotateTransform(t*53));
                for(int i=0;i<6;i++)
                {
                    dc.DrawGeometry(null,ice,B.Flake);
                    dc.PushTransform(new RotateTransform(60));
                }
                for(int i=0;i<7;i++)dc.Pop();
            }
            else if(Season==Scene.Bud)
            {
                dc.PushTransform(new ScaleTransform(1,.6+.45*Math.Cos(a*14)));
                dc.DrawGeometry(color,border,butterfly);
                dc.Pop();
            }
            else
            {
                dc.PushTransform(new RotateTransform(22+Math.Sin(a*3)*37+Math.Cos(1.88*a)*36+19*a+210*Math.Max(0,Math.Min(1,(t-8.18)/.69))));
                dc.PushTransform(new ScaleTransform(1.2,t>10.4?.44: .88+.25*Math.Cos(5.6*a)));
                dc.DrawGeometry(color,border,autumn?B.Maple:B.Petal);
                if(autumn)dc.DrawGeometry(null,glint,B.Veins);
                dc.Pop();dc.Pop();
            }
            dc.Pop();dc.Pop();
        }
    }
}
