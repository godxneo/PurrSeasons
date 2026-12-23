using System;
using System.IO;
using System.Windows.Threading;

namespace Lakeside
{
    internal static class AudioChecks
    {
        static int count;
        static void Check(bool value,string label)
        {
            if(!value) throw new Exception(label);
            count++;
        }

        static void Events(int milliseconds)
        {
            var frame=new DispatcherFrame();
            var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(milliseconds)};
            timer.Tick+=delegate {timer.Stop(); frame.Continue=false;};
            timer.Start();
            Dispatcher.PushFrame(frame);
        }

        static void Await(PlayerPanel panel)
        {
            for(int i=0;i<50 && !panel.Playing;i++) Events(100);
        }

        static void Silence(string path)
        {
            using(var writer=new BinaryWriter(File.Create(path)))
            {
                var ascii=System.Text.Encoding.ASCII;
                int length=44100*2*5;
                writer.Write(ascii.GetBytes("RIFF")); writer.Write(36+length); writer.Write(ascii.GetBytes("WAVEfmt "));
                writer.Write(16);writer.Write((short)1);writer.Write((short)1);writer.Write(44100);
                writer.Write(88200);writer.Write((short)2);writer.Write((short)16);
                writer.Write(ascii.GetBytes("data"));writer.Write(length);writer.Write(new byte[length]);
            }
        }

        internal static int Run()
        {
            string root=Directory.CreateDirectory("build/playback").FullName;
            string a=Path.Combine(root,"湖边 夏天 #1.wav"),b=Path.Combine(root,"Été & Summer 100% — 鸟鸣.wav");
            string missing=Path.Combine(root,"missing.mp3"),pref=Path.Combine(root,"test.ini");
            Silence(a); Silence(b);
            for(int i=0;i<6;i++)
            {
                Lang.Use(i);
                using(var player=new PlayerPanel(null))
                {
                    player.AddFiles(new[]{a,missing,b,a,b,@"\\server\music.wav","https://example.com/test.mp3","C:any.mp3","C:\\folder.txt"});
                    Check(player.Count==3,"only unique local tracks");
                    Check(!player.Playing,"no autoplay");
                }
            }
            Lang.Use(0);
            using(var p=new PlayerPanel(pref))
            {
                p.ClearList(); p.AddFiles(new[]{a,missing,b}); p.Volume=0;
                p.TogglePlay(); Await(p); Check(p.Playing,"WAV");
                p.Suspend(true); Check(!p.Playing,"suspend");
                p.Suspend(false); Check(p.Playing,"resume");
                p.TogglePlay(); Check(!p.Playing,"pause");
                p.Next(); Await(p); Check(p.Playing && p.TitleText==Path.GetFileNameWithoutExtension(b),"skip unavailable");
                p.Remove(1); Check(p.Count==2 && p.Playing,"remove prior");
                p.Next(); Await(p); Check(p.Playing && p.TitleText==Path.GetFileNameWithoutExtension(a),"wrap");
            }
            Lang.Use(2);
            using(var p=new PlayerPanel(pref))
            {
                Check(p.Count==2 && p.Volume==0 && !p.Playing,"restore playlist after language change");
                p.ClearList(); Check(p.Count==0 && File.Exists(a) && File.Exists(b),"clear without deleting files");
                p.AddFiles(new[]{missing,Path.Combine(root,"other-missing.wav")}); p.TogglePlay();
                Events(270); Check(!p.Playing,"all missing");
            }
            foreach(string ext in new[]{"mp3","m4a","flac","aac","wma"})
            {
                string path=Path.Combine(root,"silent."+ext);
                if(!File.Exists(path)) continue;
                using(var p=new PlayerPanel(null))
                {
                    p.AddFiles(new[]{path}); p.Volume=0; p.TogglePlay(); Await(p);
                    Check(p.Playing,"silent decode "+ext);
                    Console.WriteLine(ext+" OK");
                }
            }
            Lang.Use(0);
            return count;
        }
    }
}
