using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Lakeside
{
    // Same viewpoint across six paintings. Layer the reflected water and grass behind
    // the moving cat, using a strip of the neighbouring water and bank as textures.
    internal static class Shore
    {
        static readonly WeakReference[] cache=new WeakReference[6];
        static readonly Brush feather=Mask();
        static Brush Mask()
        {
            var mask=new RadialGradientBrush();
            mask.GradientStops.Add(new GradientStop(Colors.Black,.72));
            mask.GradientStops.Add(new GradientStop(Colors.Transparent,1));
            mask.Freeze();return mask;
        }
        internal static ImageSource SceneArt(Scene scene)
        {
            int i=(int)scene;
            var slot=cache[i];
            var hit=slot==null?null:slot.Target as ImageSource;
            if(hit!=null)return hit;
            var art=MediaFiles.Picture(scene);
            var group=new DrawingGroup();
            using(var d=group.Open())
            {
                d.DrawImage(art,new Rect(0,0,1671,941));
                bool snow=scene==Scene.Snow;
                var area=new Rect(1029,634,210,187);
                var brush=new ImageBrush(art){
                    ViewboxUnits=BrushMappingMode.RelativeToBoundingBox,
                    Viewbox=new Rect(965.0/1671,634.0/941,113.0/1671,187.0/941)
                };
                d.PushOpacityMask(feather);
                d.DrawRectangle(brush,null,area);
                d.PushClip(Brushwork.Shape(snow?
                    "M1029 776 Q1137 743 1239 727 V821 H1029 Z":
                    "M1029 772 Q1137 748 1239 723 V821 H1029 Z"));
                var bank=new ImageBrush(art){
                    ViewboxUnits=BrushMappingMode.RelativeToBoundingBox,
                    Viewbox=new Rect(942.0/1671,(snow?673.0:678.0)/941,139.0/1671,187.0/941)
                };
                d.DrawRectangle(bank,null,area);
                d.Pop();
                if(!snow)
                {
                    var random=new Random(123);
                    string[] tips={"E9EB88","F3E57E","FFEA63","FFCE64","F7BE74"};
                    var pen=Brushwork.Line(Brushwork.Ink("D0"+tips[i]),1.2);
                    for(int blade=0;blade<120;blade++)
                    {
                        double x=1038+random.NextDouble()*196, y=777-(x-1029)*.23+random.NextDouble()*8;
                        double height=6+random.NextDouble()*13;
                        var g=new StreamGeometry();
                        using(var path=g.Open()){
                            path.BeginFigure(new Point(x,y),false,false);
                            path.QuadraticBezierTo(new Point(x+4,y-height),new Point(x+4+random.NextDouble()*7,y-height),true,true);
                        }
                        d.DrawGeometry(null,pen,g);
                    }
                }
                d.Pop();
            }
            var result=new DrawingImage(group);
            result.Freeze();
            cache[i]=new WeakReference(result);return result;
        }
    }
}
