using System;
using System.Windows;
using System.Windows.Media;

namespace Lakeside
{
    internal static class Brushwork
    {
        internal static SolidColorBrush Ink(string hex)
        {
            var b = (SolidColorBrush)new BrushConverter().ConvertFromString("#" + hex);
            b.Freeze();
            return b;
        }

        internal static Pen Line(Brush color, double width)
        {
            var p = new Pen(color, width);
            p.StartLineCap = p.EndLineCap = PenLineCap.Round;
            p.LineJoin = PenLineJoin.Round;
            p.Freeze();
            return p;
        }

        internal static Geometry Shape(string path)
        {
            Geometry g = Geometry.Parse(path);
            g.Freeze();
            return g;
        }

        internal static readonly Geometry Maple = Shape("M0,8 L-8,10 -7,7 -14,5 -10,3 -14,-3 -6,-1 -8,-9 -3,-6 0,-16 3,-6 8,-9 6,-1 14,-3 10,3 14,5 7,7 8,10 Z");
        internal static readonly Geometry Veins = Shape("M1,15 Q-1,10 0,-9 M0,6 L-9,0 M0,6 L9,0");
        internal static readonly Geometry Petal = Shape("M0,8 Q-8,1 -5,-6 Q-3,-9 0,-6 Q3,-10 5,-6 Q8,0 0,8");
        internal static readonly Geometry Leaf = Shape("M-9,9 Q-16,-8 11,-12 Q12,8 -9,9");
        internal static readonly Geometry Flake = Shape("M0,-13 L0,0 M-3.6,-10 L0,-6.5 3.6,-10");
        internal static readonly Brush[] Accents = {
            Ink("487E43"), Ink("B13F60"), Ink("217557"), Ink("B64122"), Ink("9C561C"), Ink("285B91") };
        internal static readonly Brush[] Tints = {
            Ink("E3F2D5"), Ink("FFE0E6"), Ink("D4F0DC"), Ink("FFE3CA"), Ink("F6E9CE"), Ink("D8EAFB") };

        static void Stalk(DrawingContext d, string color, double weight, string path)
        {
            d.DrawGeometry(null, Line(Ink(color), weight), Shape(path));
        }
        static void Paint(DrawingContext d, string color, string path)
        {
            d.DrawGeometry(Ink(color), null, Shape(path));
        }

        // All badges use a 32 by 32 artboard about the origin.
        internal static DrawingImage Badge(Scene s)
        {
            var group = new DrawingGroup();
            using (DrawingContext d = group.Open())
            {
                d.DrawRectangle(Brushes.Transparent, null, new Rect(-16,-16,32,32));
                switch (s)
                {
                    case Scene.Bud:
                        Paint(d,"96BB43","M0,2 Q-14,3 -14,-9 Q-4,-10 0,2Z");
                        Paint(d,"529247","M0,2 Q-1,-11 14,-13 Q14,0 0,2Z");
                        Stalk(d,"477A39",1.8,"M0,13 Q-2,1 5,-4 M0,6 Q0,1 -6,-3");
                        break;
                    case Scene.Blossom:
                        for (int i = 0; i < 5; i++)
                        {
                            d.PushTransform(new RotateTransform(i*72+5));
                            d.DrawGeometry(Ink(i%2 == 0 ? "FA9BAA" : "F7849B"), Line(Ink("E47186"),.6),
                                Shape("M0,1 C-3,-1 -9,-9 -3,-14 L0,-11 3,-14 C9,-9 3,-1 0,1"));
                            Stalk(d,"FFF1D3",1,"M0,0 L0,-6");
                            d.Pop();
                        }
                        d.DrawEllipse(Ink("F6AD3D"),Line(Ink("FFF3BE"),1),new Point(),3,3);
                        break;
                    case Scene.Cicada:
                        d.PushTransform(new RotateTransform(31));
                        Paint(d,"277C60","M-5,-7 Q-5,-14 0,-14 Q5,-14 5,-7 Q6,6 0,12 Q-6,6 -5,-7");
                        Stalk(d,"A5D472",1.3,"M-3,-8 H3 M-2,1 H2 M-2,4 H2");
                        for(int i=-1;i<=1;i+=2)
                        {
                            d.PushTransform(new ScaleTransform(i,1));
                            d.DrawEllipse(Ink("204D49"),null,new Point(4,-10),2.2,2);
                            d.DrawGeometry(Ink("97D8A1"),Line(Ink("358362"),1),Shape("M2,-5 Q11,-7 11,12 Q4,13 2,-5"));
                            Stalk(d,"419567",.85,"M3,-4 L10,11 M6,2 L9,3");
                            d.Pop();
                        }
                        d.Pop();
                        break;
                    case Scene.Maple:
                        d.PushTransform(new RotateTransform(-22));
                        d.DrawGeometry(Ink("E7552C"),null,Maple);
                        d.DrawGeometry(null,Line(Ink("B13F19"),1.1),Veins);
                        d.Pop();
                        break;
                    case Scene.Bare:
                        Paint(d,"E1982A","M-8,6 Q-16,-7 8,-13 Q16,10 -8,6");
                        Paint(d,"D77D24","M-8,6 Q5,-4 8,-13 Q16,10 -8,6");
                        Stalk(d,"A96B2F",1.4,"M-14,12 Q-6,5 5,-7 M-6,4 L-5,-3 M-3,1 H5");
                        break;
                    case Scene.Snow:
                        for(int i=0;i<6;i++)
                        {
                            d.PushTransform(new RotateTransform(i*60));
                            d.DrawGeometry(null,Line(Ink("4786C6"),2.2),Flake);
                            d.Pop();
                        }
                        break;
                }
            }
            var result = new DrawingImage(group);
            result.Freeze();
            return result;
        }
    }
}
