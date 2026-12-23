using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;

// Exercise the shipped WPF window, with an isolated profile and the normal tray/notice path.
class ReleaseCheck
{
    const BindingFlags Member=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
    [DllImport("user32")] static extern IntPtr GetLastActivePopup(IntPtr h);
    [DllImport("user32")] static extern bool IsWindowEnabled(IntPtr h);
    [DllImport("user32")] static extern bool PostMessage(IntPtr h,int message,IntPtr w,IntPtr l);
    [DllImport("user32")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint process);
    static bool invoking;
    [StructLayout(LayoutKind.Sequential)]
    struct R { public int l,t,r,b; public override string ToString(){return l+","+t+".."+r+","+b;} }
    [DllImport("user32")] static extern bool GetWindowRect(IntPtr h,out R rect);
    [DllImport("user32")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32")] static extern IntPtr GetThreadDpiAwarenessContext();
    [DllImport("user32")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
    [DllImport("user32")] static extern IntPtr GetWindowDpiAwarenessContext(IntPtr h);
    [DllImport("user32")] static extern IntPtr GetParent(IntPtr h);
    [DllImport("user32")] static extern IntPtr GetWindow(IntPtr h,uint cmd);
    static void State(string id,IntPtr h) {
        R r; GetWindowRect(h,out r);
        int index=0;
        for(var a=h;index<200 && a!=IntPtr.Zero; a=GetWindow(a,3)) index++;
        Console.WriteLine("{0} {1} parent={2} visible={3} z={4} rect={5} dpi={6}",id,h,GetParent(h),IsWindowVisible(h),index,r,GetWindowDpiAwarenessContext(h));
    }
    static void Dump(Window w) {
        var d=Field(w,"deskLayer");
        if(d==null) return;
        Console.WriteLine("Context {0} {1}",GetThreadDpiAwarenessContext(),Prop(d,"Layout"));
        foreach(var name in new[]{"parent","icons","paper"}) State(name,(IntPtr)Field(d,name));
        foreach(var s in (System.Collections.IEnumerable)Field(d,"screens")){
            Console.WriteLine("target {0}",Field(s,"Area"));
            State("surface",(IntPtr)Field(s,"Container"));
            var rend=(HwndSource)Field(s,"Renderer");
            if(rend!=null) State("render",rend.Handle);
        }
        foreach(var sc in System.Windows.Forms.Screen.AllScreens) Console.WriteLine("display {0}",sc.Bounds);
    }
    static object Prop(object obj,string name){return obj.GetType().GetProperty(name,Member).GetValue(obj,null);}
    static void VerifyPixels(object layer)
    {
        var old=SetThreadDpiAwarenessContext(new IntPtr(-4));
        try {
            foreach(var s in (System.Collections.IEnumerable)Field(layer,"screens")){
                var monitor=(System.Drawing.Rectangle)Field(s,"Area");
                var source=(HwndSource)Field(s,"Renderer");
                R r;
                Verify(GetWindowRect(source.Handle,out r),"no renderer bounds");
                Console.WriteLine("Physical {0}",r);
                Verify(monitor==System.Drawing.Rectangle.FromLTRB(r.l,r.t,r.r,r.b),"renderer not filling screen");
                var view=Field(s,"View");
                var cat=(FrameworkElement)Field(view,"Cat");
                Verify(cat!=null && cat.ActualWidth>0,"wallpaper companion");
            }
        } finally { if(old!=IntPtr.Zero) SetThreadDpiAwarenessContext(old); }
    }
    static object Field(object obj,string name){return obj.GetType().GetField(name,Member).GetValue(obj);}
    static object Call(object obj,string name,params object[] args){return obj.GetType().GetMethod(name,Member).Invoke(obj,args);}
    static void Verify(bool ok,string message){if(!ok) throw new InvalidOperationException(message);}
    static void Press(Window w,string name)
    {
        var b=(Button)((Grid)w.Content).FindName(name);
        var invoke=(IInvokeProvider)new ButtonAutomationPeer(b).GetPattern(PatternInterface.Invoke);
        invoke.Invoke();
    }
    [STAThread]
    public static int Main(string[] args)
    {
        var assembly=Assembly.LoadFrom(Path.GetFullPath(args[0]));
        var windowType=assembly.GetType("Lakeside.LakeWindow",true);
        var testDir=Directory.CreateDirectory(Path.Combine("build","check-"+Guid.NewGuid().ToString("N")));
        var conf=Path.Combine(testDir.FullName,"view.ini");
        File.WriteAllLines(conf,new[]{"language=0","sound=0","wallCalendar=1"});
        var app=new Application();
        var w=(Window)Activator.CreateInstance(windowType,Member,null,new object[]{conf},null);
        Verify(w.Title=="猫见四季","Unexpected release title: "+w.Title);
        Console.WriteLine("Title "+w.Title);
        bool preview=args.Length==2 && args[1]=="--preview-only";
        if(preview){w.Opacity=0;w.ShowInTaskbar=false;w.ShowActivated=false;}
        int previous=-1;
        var clock=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(600)};
        int step=0;
        bool success=false;
        IntPtr handle=IntPtr.Zero;
        Console.WriteLine("Assembly {0}",assembly.GetName().Version);
        w.ContentRendered+=delegate{
            if(handle!=IntPtr.Zero) return;
            handle=new WindowInteropHelper(w).Handle;
            clock.Start();
        };
        AppDomain.CurrentDomain.FirstChanceException+=delegate(object sender,System.Runtime.ExceptionServices.FirstChanceExceptionEventArgs e) {
            if(!invoking) return;
            invoking=false;
            try {
                var ex=e.Exception;
                string trace=ex.StackTrace??"";
                if(trace.Contains("Lakeside.Desktop.Start")) Dump(w);
                if(trace.Contains("Lakeside.") && !(ex is FileNotFoundException))
                    Console.WriteLine("{0} {1:X}\n{2}",ex.GetType().Name,ex.HResult,trace.Substring(0,Math.Min(900,trace.Length)));
            } finally {invoking=true;}
        };
        clock.Tick+=delegate {
            try
            {
                var desk=Field(w,"deskLayer");
                if(preview){
                    Verify(desk==null,"unexpected desktop");
                    var cat=Field(Prop(w,"View"),"Cat");
                    int now=(int)Prop(cat,"Index");
                    Verify(now>previous && ((FrameworkElement)cat).ActualWidth>0,"animation stalled");
                    Console.WriteLine("White cat frame "+now);
                    previous=now;
                    if(++step==4){success=true;clock.Stop();w.Close();}
                    return;
                }
                var err=(string)Prop(w,"DesktopError");
                if(!IsWindowEnabled(handle)) {
                    // Only dismiss a message box owned by this isolated test instance.
                    var dialog=GetLastActivePopup(handle);
                    uint pid;
                    if(dialog!=handle && GetWindowThreadProcessId(dialog,out pid)!=0 && pid==System.Diagnostics.Process.GetCurrentProcess().Id)
                        PostMessage(dialog,0x10,IntPtr.Zero,IntPtr.Zero);
                    return;
                }
                switch(step++)
                {
                    case 0:
                        Console.WriteLine("Press wallpaper");
                        invoking=true; Press(w,"Wallpaper"); break;
                    case 1: case 2: case 3: case 4:
                        invoking=false;
                        Verify(desk!=null && !w.IsVisible,"Desktop start failed "+err);
                        Verify((bool)Call(desk,"Inspect"),"Desktop bounds/order");
                        Verify((bool)Call(desk,"AllRendered"),"WPF render");
                        if(step==2) {Dump(w);VerifyPixels(desk);}
                        if(step==5) Call(w,"ReturnToWindow");
                        break;
                    case 5:
                        Verify(desk!=null && w.IsVisible,"tray restore");
                        Press(w,"Wallpaper"); break;
                    case 6:
                        Verify(desk==null && w.IsVisible,"stop failed");
                        success=true; clock.Stop(); w.Close(); break;
                }
            }
            catch(Exception e)
            {
                invoking=false; Console.WriteLine(e.GetBaseException().Message);
                clock.Stop(); w.Close();
            }
        };
        app.Run(w);
        Console.WriteLine(success?"RELEASE PASS":"RELEASE FAIL");
        return success?0:1;
    }
}
