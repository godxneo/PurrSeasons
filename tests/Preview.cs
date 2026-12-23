using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;

namespace Lakeside
{
    // Record the application's WPF drawing and synthesizer, never the user's desktop or audio.
    internal static class Preview
    {
        const int Width=1280, Height=720, Frames=24, Duration=4;
        internal static void Export()
        {
            const int w=454,h=336;
            string folder="build/white-cat";
            Directory.CreateDirectory(folder);
            using(var table=new StreamWriter(folder+"/anchors.csv"))
            {
                table.WriteLine("frame,x,y");
                for(int n=0;n<600;n++)
                {
                    Point at,anchor;
                    var image=Companion.Frame(n,out at,out anchor);
                    int x=(int)Math.Round((at.X-anchor.X)*1.5)+207;
                    int y=(int)Math.Round((at.Y-anchor.Y)*1.5)+259;
                    if(x<0 || y<0 || x+image.PixelWidth>w || y+image.PixelHeight>h)throw new InvalidDataException("pose outside frame");
                    table.WriteLine(String.Format(System.Globalization.CultureInfo.InvariantCulture,"{0},{1:F3},{2:F3}",n,anchor.X,anchor.Y));
                    var src=new FormatConvertedBitmap(image,System.Windows.Media.PixelFormats.Bgra32,null,0);
                    var bytes=new byte[w*h*4];
                    src.CopyPixels(Int32Rect.Empty,bytes,w*4,(y*w+x)*4);
                    var output=new PngBitmapEncoder();
                    output.Frames.Add(BitmapFrame.Create(BitmapSource.Create(w,h,96,96,System.Windows.Media.PixelFormats.Bgra32,null,bytes,4*w)));
                    using(var file=File.Create(folder+"/cat-"+n.ToString("D4")+".png"))output.Save(file);
                }
            }
        }
        internal static void Sound()
        {
            var field=new Field();
            using(var writer=new BinaryWriter(File.Create("build/ambience.pcm")))
            {
                for(int i=0;i<6;i++)
                {
                    var samples=new short[Duration*Field.Rate];
                    field.Fill(samples,(Scene)i,78);
                    foreach(var s in samples) writer.Write(s);
                }
            }
        }

        internal static void Write(bool companion=false)
        {
            Lang.Use(0);
            if(!companion) Sound();
            var start=new ProcessStartInfo("ffmpeg",
                "-hide_banner -loglevel error -y -f rawvideo -pixel_format bgra -video_size 1280x720 -framerate 24 -i pipe:0 "+
                (companion?"-an ":"-f s16le -ar 24000 -ac 1 -i build/ambience.pcm -af afade=t=out:st=23.2:d=0.8 -c:a aac -b:a 96k ")+
                "-c:v libx264 -threads 4 -preset veryfast -crf 16 -pix_fmt yuv420p -movflags +faststart build/"+(companion?"companion.mp4":"preview.mp4"));
            start.UseShellExecute=false;
            start.CreateNoWindow=true;
            start.RedirectStandardInput=true;
            using(var ffmpeg=Process.Start(start))
            {
                var buffer=new byte[Width*Height*4];
                var settings=companion?new Preferences{Clock=false,Motion=true,Light=2,Cat=3}:new Preferences{Sound=true,Volume=78};
                var v=new LakeView(settings,new DateTime(2026,3,18,7,28,0));
                if(companion) v.Reveal(false);
                using(var output=ffmpeg.StandardInput.BaseStream)
                {
                    for(int i=0;i<6;i++)
                    {
                        var dt=new DateTime(2026,new[]{3,4,7,10,11,12}[i],18,new[]{7,10,15,17,18,22}[i],28,0);
                        for(int n=0;n<Frames*(companion?5:Duration);n++)
                        {
                            if(companion)
                            {
                                v.Tick(dt,1.0/Frames);
                                if(i==5 && n==0) v.Reveal(false); 
                            }
                            else
                            {
                                if(i==1 && n==40) v.Air.Touch(new Point(835,226));
                                if(i==2 && n==39) v.Air.Touch(new Point(272,561));
                                if(i==3 && n==26) v.Air.Touch(new Point(898,174));
                                if(i==5 && n==36) v.Air.Touch(new Point(876,550));
                                v.Tick(dt,1.0/Frames);
                                if(i==1 && n==27) v.ShowMonth();
                                if(i==2 && n==32) v.ShowPlayer();
                                if(i==4 && n==26) v.Open(true);
                                if(n==Frames*Duration-6) v.Open(false);
                                if(i==5 && n==25) v.Reveal(false);
                            }
                            var image=Checks.Draw(v,Width,Height,null);
                            image.CopyPixels(buffer,Width*4,0);
                            output.Write(buffer,0,buffer.Length);
                        }
                        Console.WriteLine("Encoded: "+Almanac.Art[i]);
                    }
                }
                ffmpeg.WaitForExit();
                if(ffmpeg.ExitCode!=0) throw new IOException("preview encoding failed");
            }
        }
    }
}
