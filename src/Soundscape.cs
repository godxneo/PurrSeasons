using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace Lakeside
{
    // Procedural mono soundscape. The envelope follows the local volume only.
    internal sealed class Field
    {
        internal const int Rate = 24000;
        const double Tau = 2 * Math.PI;
        uint random = 147129;
        double time, middle, air, hiss, gain, birdPhase, cricketPhase, otherPhase, previous;
        Scene active;
        double Noise()
        {
            random ^= random << 13; random ^= random >> 17; random ^= random << 5;
            return random * (2.0 / uint.MaxValue) - 1;
        }

        static double Chirp(double start, double duration, double t, double p, double slide, ref double phase)
        {
            double u = (t-start)/duration;
            if(u<0 || u>=1) return 0;
            phase += (p + slide*u + 105*Math.Sin(12*u))*Tau/Rate;
            if(phase>Tau) phase-=Tau;
            double v=Math.Sin(Math.PI*u);
            return v*v*(Math.Sin(phase)+.19*Math.Sin(phase*2));
        }

        double Birds(double t)
        {
            double a=t%21.2, b=(t+.35)%13.64;
            double beat = Chirp(.45,.19,a,2200,1040,ref birdPhase)
                + Chirp(.72,.105,a,3410,-670,ref birdPhase)
                + Chirp(.86,.138,a,3190,-1100,ref birdPhase)
                + Chirp(1.16,.15,a,2470,1030,ref birdPhase)
                + Chirp(8.62,.24,a,3150,-1420,ref birdPhase)
                + Chirp(8.9,.175,a,2250,670,ref birdPhase);
            return .075*beat+.041*(Chirp(3.1,.26,b,1960,1350,ref cricketPhase)
                +Chirp(3.45,.15,b,2830,-840,ref cricketPhase)+Chirp(3.66,.16,b,2550,-440,ref cricketPhase));
        }

        double Cicadas(double t)
        {
            double u=t%10.76;
            if(u>=4.25) return 0;
            double grain=.68*Noise();
            double entry=Math.Min(1,u*1.6)*Math.Min(1,(4.25-u)*.91);
            double pulse=Math.Sin(Tau*(t*72+2.72*Math.Sin(2.56*t)));
            double swell=.62+.26*Math.Sin(u*6+.65*Math.Cos(u*7))+.12*Math.Sin(23*u);
            double hz=3740+99*Math.Sin(4.7*t)+360*grain;
            cricketPhase+=Tau*hz/Rate;
            otherPhase+=Tau*(1.19*hz+540*grain)/Rate;
            if(cricketPhase>Tau) cricketPhase-=Tau;
            if(otherPhase>Tau) otherPhase-=Tau;
            return .062*entry*swell*(.58+.42*pulse)*(.45*Math.Sin(cricketPhase)
                +.32*Math.Sin(otherPhase+1.8*Math.Sin(7*t))+.83*grain);
        }

        static double Chime(double x, double hz)
        {
            if(x<0 || x>5) return 0;
            double w=hz*Tau*x;
            return Math.Min(x*72,1)*Math.Exp(-1.8*x)*
                (Math.Sin(w)+.27*Math.Sin(2.71*w)+.36*Math.Sin(1.005*w));
        }

        static double Leaf(double t, double length)
        {
            if(t<=0 || t>=length) return 0;
            double p=Math.Sin(Math.PI*t/length);
            return p*p;
        }

        // Short, separate clusters of dry leaves, with no continuous noise layer.
        double Leaves(double t)
        {
            double u=t%15.7;
            double energy=Leaf(u-.59,.52)+.73*Leaf(u-.87,.82)+.47*Leaf(u-1.8,.45)+
                .68*Leaf(u-6.2,.69)+.41*Leaf(u-6.57,.63)+
                .88*Leaf(u-10.9,1.1)+.79*Leaf(u-11.64,.68)+.52*Leaf(u-12.15,.64);
            if(energy<=0) return 0;
            double n=Noise();
            middle+=.12*(n-middle);
            air+=.52*(n-air);
            hiss+=.007*(n-hiss);
            return energy*(air-middle)*(.058+.34*Math.Abs(hiss));
        }

        double Sample()
        {
            time+=1.0/Rate;
            double tone;
            switch(active)
            {
                case Scene.Bud: case Scene.Blossom: tone=Birds(time); break;
                case Scene.Cicada: tone=Cicadas(time); break;
                case Scene.Maple: case Scene.Bare: tone=Leaves(time); break;
                default:
                    double a=time%24;
                    tone=.061*Chime(a-1.25,659.255)+.032*Chime(a-1.8,987.767)+
                         .035*Chime(a-12.51,880)+.039*Chime(a-13.44,587.33);
                    break;
            }
            previous+=.83*(tone-previous);
            if(Math.Abs(previous)<1e-9) previous=0;
            return previous;
        }

        internal void Fill(short[] samples, Scene to, int volume)
        {
            if(to==Scene.Blossom) to=Scene.Bud;
            if(to==Scene.Bare) to=Scene.Maple;
            for(int i=0;i<samples.Length;i++)
            {
                if(active!=to && gain<.0001) { active=to; time=0; }
                double target=active==to?volume*.0085:0;
                gain+=(target-gain)*(target>gain?.00023:.00165);
                samples[i]=(short)Math.Round(Math.Min(1, Math.Max(-1, Sample()*gain))*32760);
            }
        }
    }

    // Queue three 50 ms buffers. No mixer settings, files or input devices are touched.
    internal sealed class Soundscape : IDisposable
    {
        [StructLayout(LayoutKind.Sequential)]
        struct Format
        {
            public ushort tag, channels;
            public uint rate, bytes;
            public ushort block, bits, extra;
        }
        [StructLayout(LayoutKind.Sequential)]
        struct Header
        {
            public IntPtr data;
            public uint length, recorded;
            public IntPtr user;
            public uint flags, loops;
            public IntPtr next, reserved;
        }
        [DllImport("winmm.dll")] static extern uint waveOutOpen(out IntPtr h, uint id, ref Format f, IntPtr cb, IntPtr state, uint flags);
        [DllImport("winmm.dll")] static extern uint waveOutPrepareHeader(IntPtr h, IntPtr p, int size);
        [DllImport("winmm.dll")] static extern uint waveOutWrite(IntPtr h, IntPtr p, int size);
        [DllImport("winmm.dll")] static extern uint waveOutReset(IntPtr h);
        [DllImport("winmm.dll")] static extern uint waveOutUnprepareHeader(IntPtr h, IntPtr p, int size);
        [DllImport("winmm.dll")] static extern uint waveOutClose(IntPtr h);
        readonly AutoResetEvent ready = new AutoResetEvent(false);
        readonly Thread worker;
        volatile int volume;
        volatile Scene target;
        volatile bool done;
        internal volatile bool Unavailable;

        internal Soundscape()
        {
            worker = new Thread(Run) { IsBackground = true, Name = "Lake sound" };
            worker.Start();
        }

        internal void Set(Scene picture,int level)
        {
            target=picture;
            volume=level;
            if (level==0) Unavailable=false;
            ready.Set();
        }

        void Run()
        {
            while(!done)
            {
                if(volume==0 || Unavailable) { ready.WaitOne(); continue; }
                if(!Play()) Unavailable=true;
            }
        }

        bool Play()
        {
            var f=new Format { tag=1,channels=1,rate=Field.Rate,bytes=Field.Rate*2,block=2,bits=16 };
            IntPtr device;
            if(waveOutOpen(out device,uint.MaxValue,ref f,ready.SafeWaitHandle.DangerousGetHandle(),IntPtr.Zero,0x50000)!=0)
                return false;
            var synth=new Field();
            var samples=new short[Field.Rate/20];
            int size=Marshal.SizeOf(typeof(Header));
            var buffers=new IntPtr[3];
            int count=0;
            try
            {
                for(int i=0;i<buffers.Length;i++)
                {
                    var p=Marshal.AllocHGlobal(size+samples.Length*2);
                    buffers[i]=p;
                    Marshal.StructureToPtr(new Header { data=IntPtr.Add(p,size), length=(uint)(samples.Length*2) },p,false);
                    if(waveOutPrepareHeader(device,p,size)!=0) return false;
                    count++;
                }
                int fading=0, index=0;
                while(!done)
                {
                    IntPtr p=buffers[index];
                    var h=(Header)Marshal.PtrToStructure(p,typeof(Header));
                    if((h.flags & 16)!=0) { ready.WaitOne(150); continue; }
                    int v=volume;
                    fading=v==0 ? fading+1 : 0;
                    if(fading>6) break;
                    synth.Fill(samples,target,v);
                    Marshal.Copy(samples,0,h.data,samples.Length);
                    if(waveOutWrite(device,p,size)!=0) return false;
                    index=(index+1)%buffers.Length;
                }
                return true;
            }
            finally
            {
                waveOutReset(device);
                for(int i=0;i<buffers.Length;i++)
                {
                    if(i<count && waveOutUnprepareHeader(device,buffers[i],size)!=0) continue;
                    if(buffers[i]!=IntPtr.Zero) Marshal.FreeHGlobal(buffers[i]);
                }
                waveOutClose(device);
            }
        }

        public void Dispose()
        {
            done=true;
            ready.Set();
            if(worker.Join(1500)) ready.Dispose();
        }
    }
}
