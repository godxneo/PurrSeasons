using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Media;
using Rectangle = System.Drawing.Rectangle;

namespace Lakeside
{
    // Each screen gets a separate non-activating child, never an overlay above the icons.
    internal sealed class Desktop : IDisposable
    {
        const int Child=0x40000000, ClipChildren=0x02000000, ClipSiblings=0x04000000;
        const int Transparent=0x20, NoActivate=0x08000000, Layered=0x80000, Visible=0x10000000;
        const uint ShowQuietly=0x50;
        static readonly IntPtr None=IntPtr.Zero;
        [StructLayout(LayoutKind.Sequential)]
        struct Bounds { public int left,top,right,bottom; }
        [StructLayout(LayoutKind.Sequential)]
        struct MonitorInfo { public int size; public Bounds area,work; public uint flags; }
        delegate bool MonitorCallback(IntPtr monitor,IntPtr dc,IntPtr bounds,IntPtr data);
        [DllImport("user32")] static extern bool EnumDisplayMonitors(IntPtr dc,IntPtr clip,MonitorCallback callback,IntPtr data);
        [DllImport("user32",CharSet=CharSet.Unicode)] static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
        [DllImport("user32",CharSet=CharSet.Unicode)] static extern IntPtr FindWindow(string cls,string title);
        [DllImport("user32",CharSet=CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string title);
        [DllImport("user32")] static extern IntPtr GetWindow(IntPtr h,uint cmd);
        [DllImport("user32")] static extern IntPtr GetParent(IntPtr h);
        [DllImport("user32")] static extern bool IsWindow(IntPtr h);
        [DllImport("user32")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32")] static extern bool GetWindowRect(IntPtr h,out Bounds rect);
        [DllImport("user32")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32")] static extern IntPtr GetShellWindow();
        [DllImport("user32")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
        [DllImport("user32")] static extern IntPtr GetWindowDpiAwarenessContext(IntPtr h);
        [DllImport("user32")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
        [DllImport("user32")] static extern int MapWindowPoints(IntPtr from,IntPtr to,ref Bounds rect,int count);
        [DllImport("user32",CharSet=CharSet.Unicode)] static extern IntPtr SendMessageTimeout(IntPtr h,uint msg,IntPtr w,IntPtr l,uint flags,uint timeout,out IntPtr result);
        [DllImport("user32",CharSet=CharSet.Unicode,SetLastError=true)]
        static extern IntPtr CreateWindowEx(int ex,string cls,string title,int style,int x,int y,int width,int height,IntPtr parent,IntPtr menu,IntPtr app,IntPtr param);
        [DllImport("user32")] static extern bool SetLayeredWindowAttributes(IntPtr hwnd,uint key,byte alpha,uint flags);
        [DllImport("user32",SetLastError=true)] static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
        [DllImport("user32")] static extern bool DestroyWindow(IntPtr h);
        [DllImport("user32")] static extern bool IsIconic(IntPtr h);
        [DllImport("user32")] static extern bool IsZoomed(IntPtr h);

        // WPF's controller can be system-aware, while Explorer uses a per-monitor context.
        // Never mix cached WinForms logical bounds with Explorer's child HWND coordinates.
        struct HostCoordinates : IDisposable
        {
            readonly IntPtr previous;
            internal HostCoordinates(IntPtr host)
            {
                previous=None;
                try { previous=SetThreadDpiAwarenessContext(GetWindowDpiAwarenessContext(host)); }
                catch(EntryPointNotFoundException) { }
            }
            public void Dispose() { if(previous!=None) SetThreadDpiAwarenessContext(previous); }
        }

        static List<MonitorInfo> Monitors()
        {
            var result=new List<MonitorInfo>();
            if(!EnumDisplayMonitors(None,None,delegate(IntPtr monitor,IntPtr dc,IntPtr rect,IntPtr data) {
                var info=new MonitorInfo{size=Marshal.SizeOf(typeof(MonitorInfo))};
                if(!GetMonitorInfo(monitor,ref info)) return false;
                result.Add(info);
                return true;
            },None)) result.Clear();
            result.Sort(delegate(MonitorInfo a,MonitorInfo b){
                int left=a.area.left.CompareTo(b.area.left);
                return left!=0?left:a.area.top.CompareTo(b.area.top);
            });
            return result;
        }

        static Rectangle Area(Bounds b) {return Rectangle.FromLTRB(b.left,b.top,b.right,b.bottom);}

        sealed class Surface : IDisposable
        {
            internal HwndSource Renderer;
            internal IntPtr Container;
            internal LakeView View;
            internal Rectangle Area;
            internal bool Covered;
            public void Dispose()
            {
                if(Renderer!=null && !Renderer.IsDisposed) Renderer.Dispose();
                if(Container!=None && IsWindow(Container) && Owner(Container)==System.Diagnostics.Process.GetCurrentProcess().Id)
                    DestroyWindow(Container);
                Container=None;
            }
        }

        readonly List<Surface> screens=new List<Surface>();
        IntPtr parent,icons,paper,progman;
        bool raised;
        internal bool Covered {get;private set;}
        internal bool Fullscreen {get;private set;}
        internal string Layout
        {
            get
            {
                string result=(raised?"raised":"classic")+" x"+screens.Count;
                foreach(var s in screens) result+=" "+s.Area.Width+"x"+s.Area.Height;
                return result;
            }
        }
        static uint Owner(IntPtr hwnd)
        {
            uint pid; GetWindowThreadProcessId(hwnd,out pid); return pid;
        }

        bool Resolve()
        {
            var shell=Owner(progman);
            icons=FindWindowEx(progman,None,"SHELLDLL_DefView",null);
            paper=FindWindowEx(progman,None,"WorkerW",null);
            if(icons!=None && paper!=None && Owner(paper)==shell && IsWindowVisible(paper))
            {
                parent=progman;
                raised=true;
                return true;
            }
            raised=false;
            // On earlier builds the wallpaper is a separate top-level WorkerW, below the icon host.
            var top=progman;
            while(true)
            {
                if(Owner(top)==shell)
                {
                    icons=FindWindowEx(top,None,"SHELLDLL_DefView",null);
                    if(icons!=None)
                    {
                        paper=FindWindowEx(None,top,"WorkerW",null);
                        if(paper!=None && Owner(paper)==shell && IsWindowVisible(paper)
                            && FindWindowEx(paper,None,"SHELLDLL_DefView",null)==None)
                        {
                            parent=paper;
                            return true;
                        }
                    }
                }
                top=FindWindowEx(None,top==progman?None:top,"WorkerW",null);
                if(top==None) break;
            }
            return false;
        }

        internal void Start(LakeView model)
        {
            progman=FindWindow("Progman",null);
            if(progman==None || Owner(progman)!=Owner(GetShellWindow())) throw new InvalidOperationException("未找到资源管理器桌面");
            IntPtr unused;
            if(!Resolve())
            {
                // Ask Explorer to expose the wallpaper surface. Do not change its styles or system wallpaper.
                SendMessageTimeout(progman,0x052C,new IntPtr(13),new IntPtr(1),2,650,out unused);
                if(!Resolve())
                {
                    SendMessageTimeout(progman,0x052C,None,None,2,650,out unused);
                    if(!Resolve()) throw new InvalidOperationException("未找到独立的壁纸图层");
                }
            }
            List<MonitorInfo> displays;
            using(new HostCoordinates(parent)) displays=Monitors();
            if(displays.Count==0) throw new InvalidOperationException("无法设置壁纸位置");
            foreach(var display in displays)
            {
                var s=new Surface();
                screens.Add(s);
                s.View=new LakeView(model.Settings.Copy(),DateTime.Now,true);
                s.View.Mirror(model);
                using(new HostCoordinates(parent))
                {
                    s.Area=Area(display.area);
                    var b=display.area;
                    MapWindowPoints(None,parent,ref b,2);
                    int w=b.right-b.left, h=b.bottom-b.top;
                    // Keep the HWND which needs layered styling separate from WPF's opaque render target.
                    s.Container=CreateWindowEx(NoActivate|Transparent|(raised?Layered:0),"STATIC","FourSeasonsLake.Surface",
                        Child|ClipChildren|ClipSiblings,b.left,b.top,w,h,parent,None,None,None);
                    if(s.Container==None || (raised && !SetLayeredWindowAttributes(s.Container,0,255,2)))
                        throw new InvalidOperationException("桌面图层不可用");
                    var param=new HwndSourceParameters("FourSeasonsLake.View",w,h) {
                        ParentWindow=s.Container, WindowStyle=Child|ClipSiblings|Visible,
                        ExtendedWindowStyle=NoActivate, PositionX=0, PositionY=0 };
                    s.Renderer=new HwndSource(param);
                    s.Renderer.SizeToContent=System.Windows.SizeToContent.Manual;
                    s.Renderer.CompositionTarget.BackgroundColor=Color.FromRgb(35,57,73);
                    s.Renderer.RootVisual=s.View.Root;
                    if(!SetWindowPos(s.Container,raised?icons:None,b.left,b.top,w,h,ShowQuietly))
                        throw new InvalidOperationException("无法设置壁纸位置");
                }
            }
            if(!Inspect()) throw new InvalidOperationException(InvalidSize?"无法设置壁纸位置":"无法确认桌面图标位于壁纸上方");
        }

        static bool Before(IntPtr first,IntPtr last)
        {
            // GW_HWNDNEXT walks downward through siblings.
            for(int n=0;n<512 && first!=None;n++)
            {
                if(first==last) return true;
                first=GetWindow(first,2);
            }
            return false;
        }

        internal bool InvalidSize {get;private set;}
        internal bool Inspect()
        {
            InvalidSize=false;
            if(!IsWindow(parent) || !IsWindow(icons) || !IsWindow(paper) || !IsWindowVisible(parent)) return false;
            using(new HostCoordinates(parent)) return InspectInHost();
        }

        bool InspectInHost()
        {
            var current=Monitors();
            if(current.Count==0 || current.Count!=screens.Count) {InvalidSize=true; return false;}
            var front=GetForegroundWindow();
            Bounds cover;
            bool app=GetWindowRect(front,out cover) && front!=None && !IsIconic(front)
                && front!=progman && front!=GetParent(icons) && front!=paper && front!=parent;
            Covered=true; Fullscreen=false;
            for(int i=0;i<screens.Count;i++)
            {
                var s=screens[i]; var a=s.Area; var r=Area(current[i].work);
                if(Area(current[i].area)!=a) {InvalidSize=true; return false;}
                if(s.Renderer==null || s.Renderer.IsDisposed ||
                    !IsWindowVisible(s.Container) || GetParent(s.Container)!=parent || GetParent(s.Renderer.Handle)!=s.Container) return false;
                Bounds actual;
                if(!GetWindowRect(s.Container,out actual) || Math.Abs(actual.left-a.Left)>2 || Math.Abs(actual.top-a.Top)>2 ||
                    Math.Abs(actual.right-a.Right)>2 || Math.Abs(actual.bottom-a.Bottom)>2) {InvalidSize=true; return false;}
                if(raised)
                {
                    if(!Before(icons,s.Container) || !Before(s.Container,paper)) return false;
                }
                else if(!Before(GetParent(icons),paper)) return false;
                bool full=app && cover.left<=a.Left && cover.right>=a.Right && cover.top<=a.Top && cover.bottom>=a.Bottom;
                s.Covered=full || (app && IsZoomed(front) && cover.left<=r.Left && cover.right>=r.Right &&
                    cover.top<=r.Top && cover.bottom>=r.Bottom);
                Covered &= s.Covered;
                Fullscreen |= full;
            }
            return true;
        }

        internal bool AllRendered()
        {
            using(new HostCoordinates(parent))
            return screens.Count>0 && screens.TrueForAll(s=>{
                Bounds b;
                return s.View.Root.ActualWidth>0 && s.View.Air.ActualWidth==1280 &&
                    GetWindowRect(s.Renderer.Handle,out b) && Math.Abs(b.right-b.left-s.Area.Width)<3 &&
                    Math.Abs(b.bottom-b.top-s.Area.Height)<3 && IsWindowVisible(s.Renderer.Handle) &&
                    s.View.Find<System.Windows.Controls.Grid>("Chrome").Visibility!=System.Windows.Visibility.Visible;
            });
        }

        internal void Sync(LakeView controller)
        {
            foreach(var s in screens) s.View.Mirror(controller);
        }

        internal void Frame(DateTime now,double dt)
        {
            foreach(var s in screens)
                if(!s.Covered) s.View.Tick(now,dt);
        }

        public void Dispose()
        {
            foreach(var screen in screens) screen.Dispose();
            screens.Clear();
        }
    }
}
