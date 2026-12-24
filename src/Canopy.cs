// EXPERIMENTAL: tree-canopy sway prototype. Excluded from the build in
// build.ps1; kept for reference. Do not ship without re-testing.
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;

namespace Lakeside
{
    // Art is registered in 1280 x 720 coordinates. Separate the limbs at load time
    // so their silhouettes can move independently in front of the unmoving sky.
    internal sealed class TreeMaterials
    {
        static readonly WeakReference[] cache=new WeakReference[6];
        internal readonly BitmapSource Underlay;
        internal readonly Material Bark;
        internal readonly Rect Box;
        internal static TreeMaterials Get(Scene scene)
        {
            int i=(int)scene;
            var result=cache[i]==null?null:cache[i].Target as TreeMaterials;
            if(result==null) { result=new TreeMaterials(scene);cache[i]=new WeakReference(result); }
            return result;
        }

        // Limit the key to the crown above the mountain ridge and beside the sun.
        static bool Crown(double x,double y,Scene s)
        {
            if(x<347 || x>1125 || y>412) return false;
            if(x<550 && y>361) return false;
            if(x<410 && s!=Scene.Cicada && s!=Scene.Maple) return false;
            if(x<369 && y>298 || x>1100 && y>325) return false;
            if(y>395 && s!=Scene.Cicada) return false;
            if(x>700 && y>Math.Max(357,(s==Scene.Cicada?416:400)-(x-700)*.49) && x<1010) return false;
            if(x>=881 && x<=1005 && y>338) return false;
            if(s==Scene.Bare && x<650 && y>387) return false;
            if(x>=1010 && y>357) return false;
            return true;
        }

        static bool Wood(int rgba,Scene s,double y)
        {
            int r=(rgba>>16)&255,g=(rgba>>8)&255,b=rgba&255;
            switch(s)
            {
                case Scene.Bud: return g<198 || b<162 || g-b>50 || r-g>31;
                case Scene.Blossom: return g<200 || r-g>(y>316?38:25) || g-b>55 || b<162 || (r>229 && g<215);
                case Scene.Cicada: return (g>b+15 && (g>r || b<148)) || b<105 || (g<147 && y<318);
                case Scene.Maple: return g<140 || r-g>112 || b<60;
                case Scene.Bare: return g<139 || b<105 || r-g>80;
                // Snow highlights and dark twigs both belong to the same limb.
                default: return g<145 || (r>207 && g>200 && b>215) || (b<185 && g<169) || r<120;
            }
        }

        static BitmapSource Bitmap(int[] pixels,int w,int h)
        {
            var img=BitmapSource.Create(w,h,96,96,PixelFormats.Pbgra32,null,pixels,w*4);
            img.Freeze(); return img;
        }

        // Smooth the newly visible strip without softening the painting outside it.
        static void Diffuse(int[] src,int[] dst,int width,int height,int step,int stride)
        {
            const int radius=10, count=radius*2+1;
            for(int j=0;j<height;j++)
            {
                int offset=j*stride;
                int r=0,g=0,b=0;
                for(int k=-radius;k<width;k++)
                {
                    if(k==-radius) {
                        int first=src[offset];
                        r=(first>>16&255)*radius; g=(first>>8&255)*radius; b=(first&255)*radius;
                    }
                    int a=src[offset+Math.Min(width-1,k+radius)*step];
                    r+=a>>16&255; g+=a>>8&255; b+=a&255;
                    if(k<0) continue;
                    dst[offset+k*step]=unchecked((int)0xff000000)|((r+10)/count<<16)|((g+10)/count<<8)|(b+10)/count;
                    int c=src[offset+Math.Max(0,k-radius)*step];
                    r-=c>>16&255; g-=c>>8&255; b-=c&255;
                }
            }
        }

        TreeMaterials(Scene scene)
        {
            BitmapSource source=MediaFiles.Picture(scene);
            double sx=source.PixelWidth/1280.0,sy=source.PixelHeight/720.0;
            int left=(int)(326*sx), w=(int)(1140*sx)-left, h=(int)(422*sy);
            Box=new Rect(left/sx,0,w/sx,h/sy);
            int[] art=new int[w*h], behind=new int[w*h], distance=new int[w*h];
            if(source.Format!=PixelFormats.Pbgra32 && source.Format!=PixelFormats.Bgra32 &&
               source.Format!=PixelFormats.Bgr32)
                source=new FormatConvertedBitmap(source,PixelFormats.Pbgra32,null,0);
            source.CopyPixels(new Int32Rect(left,0,w,h),art,w*4,0);
            for(int y=0,n=0;y<h;y++)
            {
                double v=y/sy;
                for(int x=0;x<w;x++,n++)
                {
                    double u=(x+left)/sx;
                    art[n]|=unchecked((int)0xff000000);
                    bool tree=Crown(u,v,scene) && Wood(art[n],scene,v);
                    distance[n]=tree?0:10000;
                }
            }
            // A narrow feather retains the fine pigment around individual twigs.
            for(int i=0;i<w*h;i++){
                if(i%w>0) distance[i]=Math.Min(distance[i],distance[i-1]+1);
                if(i>=w) distance[i]=Math.Min(distance[i],distance[i-w]+1);
            }
            for(int i=w*h-1;i>=0;i--){
                if(i%w<w-1) distance[i]=Math.Min(distance[i],distance[i+1]+1);
                if(i+w<w*h) distance[i]=Math.Min(distance[i],distance[i+w]+1);
            }
            // Extend just the nearest exposed sky beneath the moving silhouettes.
            // An inward breadth-first pass visits each texel once per scene.
            int fringe=scene==Scene.Blossom?11:scene==Scene.Cicada?5:7;
            int[] queue=new int[w*h];
            int tail=0;
            for(int i=0;i<art.Length;i++)
            {
                int d=distance[i];
                if(d>=fringe) {
                    behind[i]=art[i]; art[i]=0;
                    if(d==fringe) queue[tail++]=i;
                }
                else if(d>fringe-3)
                {
                    int alpha=d==fringe-2?174:84;
                    int rgb=art[i];
                    art[i]=(alpha<<24)|(((((rgb>>16)&255)*alpha)/255)<<16)|
                        (((((rgb>>8)&255)*alpha)/255)<<8)|((rgb&255)*alpha/255);
                }
            }
            for(int head=0;head<tail;head++)
            {
                int i=queue[head];
                if(i%w!=0 && behind[i-1]==0) {behind[i-1]=behind[i];queue[tail++]=i-1;}
                if(i%w<w-1 && behind[i+1]==0) {behind[i+1]=behind[i];queue[tail++]=i+1;}
                if(i>=w && behind[i-w]==0) {behind[i-w]=behind[i];queue[tail++]=i-w;}
                if(i+w<art.Length && behind[i+w]==0) {behind[i+w]=behind[i];queue[tail++]=i+w;}
            }
            var blend=new int[behind.Length];
            Diffuse(behind,queue,w,h,1,w);
            Diffuse(queue,blend,h,w,w,1);
            Diffuse(blend,queue,w,h,1,w);
            Diffuse(queue,blend,h,w,w,1);
            for(int i=0;i<behind.Length;i++)
                if(distance[i]<fringe) behind[i]=blend[i];
            Underlay=Bitmap(behind,w,h);
            var brush=new ImageBrush(Bitmap(art,w,h)){Stretch=Stretch.Fill};
            brush.Freeze();
            Bark=new DiffuseMaterial(brush);
            Bark.Freeze();
        }
    }

    // The origin of each joint is attached to the preceding bone. Loads from
    // leaves or snow change the period, stiffness and damping of the branches.
    internal sealed class Canopy : Grid
    {
        internal readonly Scene Season;
        readonly TreeMaterials paint;
        readonly MeshGeometry3D shell=new MeshGeometry3D();
        readonly Model3DGroup models=new Model3DGroup();
        readonly Limb[] limbs;
        readonly Point[] rest;
        readonly int[] group;
        readonly Vector3D[] flutter;
        readonly int[] twig;
        readonly double[] flutterAngle;
        readonly double rate;
        double time,elapsed,force;
        internal double Excursion {get;private set;}

        sealed class Limb
        {
            internal readonly Point3D[] bind,pos;
            readonly double[] angle,speed,turn,twist;
            readonly double phase,mass;
            readonly int count;
            internal Limb(double phase,double mass,params int[] coords)
            {
                this.phase=phase;this.mass=mass;
                count=coords.Length/3;
                pos=new Point3D[count];bind=new Point3D[count];
                angle=new double[count];speed=new double[count];turn=new double[count];twist=new double[count];
                for(int i=0;i<count;i++) pos[i]=bind[i]=new Point3D(coords[3*i],coords[3*i+1],coords[3*i+2]);
            }

            internal void Strike(double force)
            {
                for(int i=1;i<count;i++) speed[i]+=force*(.05+.035*i)/mass;
            }

            internal void Step(double t,double dt,double strength)
            {
                double gust=.81+.25*Math.Sin(.76*t)+.18*Math.Sin(1.13*t+1.7);
                double lateral=0,turning=0;
                for(int i=1;i<count;i++)
                {
                    double f=(double)i/(count-1);
                    double tau=t-.107*i-.09*phase;
                    double wind=gust*(Math.Sin(1.84*tau+.38*phase)+.39*Math.Sin(3.3*tau+phase)
                        +.2*f*Math.Cos(5.1*tau+phase*2));
                    double target=(.006+.015*f)*wind*strength/mass;
                    double frequency=(4.25+3*f)/mass;
                    speed[i]+=dt*(frequency*frequency*(target-angle[i])-1.44*frequency*speed[i]);
                    angle[i]+=speed[i]*dt;
                    lateral+=angle[i];
                    turning+=(.006+.008*f)*Math.Sin(1.72*tau+phase+.6)*strength;
                    turn[i]=lateral;
                    twist[i]=turning;
                    Vector3D v=bind[i]-bind[i-1];
                    double x=Math.Cos(turning)*v.X+Math.Sin(turning)*v.Z;
                    double z=Math.Cos(turning)*v.Z-Math.Sin(turning)*v.X;
                    double c=Math.Cos(lateral),s=Math.Sin(lateral);
                    pos[i]=pos[i-1]+new Vector3D(c*x-s*v.Y,s*x+c*v.Y,z);
                }
            }

            internal Vector3D Offset(double x,double y)
            {
                if(x>=bind[0].X) return new Vector3D();
                int i=1;
                while(i<count-1 && x<bind[i].X) i++;
                double f=(x-bind[i-1].X)/(bind[i].X-bind[i-1].X);
                Vector3D d=pos[i-1]-bind[i-1];
                d+=f*(pos[i]-bind[i]-d);
                double r=turn[i-1]+f*(turn[i]-turn[i-1]);
                double height=y-bind[i-1].Y-f*(bind[i].Y-bind[i-1].Y);
                d.X-=Math.Sin(r)*height;
                d.Y+=(Math.Cos(r)-1)*height;
                d.Z+=height*(twist[i-1]+f*(twist[i]-twist[i-1]));
                return d;
            }
        }

        static double Clamp(double x) { return x<0?0:x>1?1:x; }
        static double Blend(double x) { x=Clamp(x);return x*x*(3-2*x); }
        // Boundaries pass between the forks in the six registered paintings.
        static double Seam(int band,double x)
        {
            if(band==0) return 0;
            if(band==3) return 422;
            if(band==1) return 143-24*Blend((x-500)/140)-20*Blend((x-670)/160);
            return 364-44*Blend((x-440)/112)-30*Blend((x-550)/145)-56*Blend((x-700)/155);
        }

        internal Canopy(Scene scene)
        {
            Season=scene;
            IsHitTestVisible=false; Width=1280;Height=720;
            paint=TreeMaterials.Get(scene);
            rate=scene==Scene.Snow?1.28:scene==Scene.Bare?.89:scene==Scene.Cicada?1.08:1;
            limbs=new[]{
                new Limb(2.0,rate, 1100,102,0, 960,33,-56, 813,44,-110, 673,65,-132, 519,100,-47, 327,101,-73),
                new Limb(0,rate, 1100,246,0, 947,243,30, 827,206,61, 712,265,117, 585,292,172, 439,332,140, 325,340,118),
                new Limb(-2.8,rate*1.05, 1100,246,0, 947,243,30, 878,222,32, 810,287,53, 692,355,104, 561,371,162, 325,376,127),
                new Limb(4.3,rate, 1100,294,0, 1002,296,-33, 932,314,-69, 804,343,-111)
            };
            var back=new Image{Source=paint.Underlay,Stretch=Stretch.Fill,HorizontalAlignment=HorizontalAlignment.Left,
                VerticalAlignment=VerticalAlignment.Top,Width=paint.Box.Width,Height=paint.Box.Height,
                Margin=new Thickness(paint.Box.Left,0,0,0)};
            Children.Add(back);
            var view=new Viewport3D {IsHitTestVisible=false,ClipToBounds=false,
                Camera=new OrthographicCamera(new Point3D(640,360,1800),new Vector3D(0,0,-1),new Vector3D(0,1,0),1280)};
            var uv=new PointCollection();
            var triangles=new Int32Collection();
            const int across=53,down=11;
            rest=new Point[3*(across+1)*(down+1)];
            group=new int[rest.Length];
            // Local pivots follow the fine terminal twigs, separate from the four load-bearing limbs.
            int[] pivots={522,101, 607,70, 695,46, 710,100, 890,73, 987,106,
                479,327, 487,304, 565,270, 658,180, 689,257, 806,187, 835,227, 915,154, 1050,166,
                643,357, 708,342, 770,317, 883,315, 984,302, 1060,304};
            flutter=new Vector3D[rest.Length];
            twig=new int[rest.Length];
            flutterAngle=new double[pivots.Length/2];
            int n=0;
            for(int band=0;band<3;band++)
            for(int row=0;row<=down;row++)
            for(int col=0;col<=across;col++)
            {
                double x=paint.Box.Left+paint.Box.Width*col/across;
                double y=Seam(band,x)+(Seam(band+1,x)-Seam(band,x))*row/down;
                rest[n]=new Point(x,y);group[n]=band;
                double best=85;
                for(int j=0;j<pivots.Length;j+=2)
                {
                    double rx=x-pivots[j],ry=y-pivots[j+1],dist=Math.Sqrt(rx*rx+ry*ry);
                    if(dist>=best) continue;
                    best=dist;twig[n]=j/2;
                    double influence=Blend((85-dist)/56)*Blend((-rx+22)/46);
                    flutter[n]=influence*new Vector3D(-ry,rx,rx*.55);
                }
                uv.Add(new Point((x-paint.Box.Left)/paint.Box.Width,y/paint.Box.Height));
                if(row>0 && col>0)
                {
                    int a=n-across-2;
                    triangles.Add(a);triangles.Add(n-1);triangles.Add(n);
                    triangles.Add(a);triangles.Add(n);triangles.Add(a+1);
                }
                n++;
            }
            uv.Freeze();triangles.Freeze();shell.TextureCoordinates=uv;shell.TriangleIndices=triangles;
            models.Children.Add(new AmbientLight(Colors.White));
            models.Children.Add(new GeometryModel3D(shell,paint.Bark));
            view.Children.Add(new ModelVisual3D {Content=models});
            Children.Add(view);
            Pose();
        }

        internal void Push(Point p)
        {
            if(p.X<326 || p.Y>418) return;
            int hit=p.Y<Seam(1,p.X)?0:p.Y<Seam(2,p.X)?1:p.X>815?3:2;
            for(int i=0;i<limbs.Length;i++) limbs[i].Strike(i==hit?-.64:-.18);
        }

        internal void Advance(double dt,int wind,int weather,bool eco)
        {
            elapsed+=Math.Min(dt,.25);
            if(elapsed<(eco?.095:.029)) return;
            double strength=(wind==1?.29:wind==3?.96:.59)*(weather==2?1.12:1);
            force=strength;
            int count=(int)Math.Ceiling(elapsed*65);
            double step=elapsed/count;
            for(int k=0;k<count;k++){
                time+=step;
                foreach(var limb in limbs) limb.Step(time,step,strength);
            }
            elapsed=0; Pose();
        }

        internal Point3D Project(int band,double x,double y)
        {
            var motion=limbs[1].Offset(x,y);
            if(band==0) motion+=(limbs[0].Offset(x,y)-motion)*Blend((945-x)/290);
            if(band==2)
            {
                motion+=(limbs[2].Offset(x,y)-motion)*Blend((855-x)/192);
                if(x>805) motion+=(limbs[3].Offset(x,y)-motion)*Blend((x-805)/87)*Blend((y-245)/60);
            }
            // At dense forks retain the common joint until the two silhouettes diverge.
            double split=band==0?Seam(1,x)-y:band==2?y-Seam(2,x):100;
            if(band!=1)
            {
                double join=1-Blend(split/34);
                motion+=(limbs[1].Offset(x,y)-motion)*join;
            }
            motion*=Blend(y/40)*Blend((422-y)/44);
            double depth=band==0?-40:band==1?30:60;
            // Only the change in depth affects projection. The rest pose matches the illustration.
            double magnify=1800/(1800-motion.Z);
            return new Point3D(640+(x+motion.X-640)*magnify,360-(y+motion.Y-360)*magnify,depth+motion.Z);
        }

        void Pose()
        {
            for(int i=0;i<flutterAngle.Length;i++)
                flutterAngle[i]=.061*force/rate*(Math.Sin(time*4.3+i*2.16)+.4*Math.Sin(time*6.7+i))*
                    Blend(time*3);
            var pts=new Point3DCollection(rest.Length);
            for(int i=0;i<rest.Length;i++)
            {
                var v=Project(group[i],rest[i].X,rest[i].Y);
                var curl=flutter[i]*flutterAngle[twig[i]];
                pts.Add(new Point3D(v.X+curl.X,v.Y-curl.Y,v.Z+curl.Z));
            }
            pts.Freeze();
            shell.Positions=pts;
            var tip=Project(1,439,332);
            Excursion=Math.Abs(720-tip.Y-332);
        }
    }
}
