using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace AzukiDesk {
// Queries window metadata only; never captures content or activates another app.
internal static class Fullscreen {
    internal static bool Active() {
        if(Environment.OSVersion.Platform==PlatformID.Win32NT)return WindowsActive();
#if NET8_0_OR_GREATER
        if(Environment.GetEnvironmentVariable("XDG_SESSION_TYPE")=="wayland")return false;
        if(RuntimeInformation.IsOSPlatform(OSPlatform.OSX))return MacActive();
        return X11Active();
#else
        return false;
#endif
    }
    internal static bool Covers(double x,double y,double w,double h,double sx,double sy,double sw,double sh) {
        return sw>0&&sh>0&&Math.Abs(x-sx)<=2&&Math.Abs(y-sy)<=2&&Math.Abs(w-sw)<=2&&Math.Abs(h-sh)<=2;
    }
    static bool WindowsActive(){
        IntPtr hwnd=GetForegroundWindow();uint pid;
        GetWindowThreadProcessId(hwnd,out pid);if(pid==Process.GetCurrentProcess().Id)return false;
        return WindowIsFullscreen(hwnd);
    }
    internal static bool WindowIsFullscreen(IntPtr hwnd){
        if(hwnd==IntPtr.Zero||hwnd==GetShellWindow()||hwnd==GetDesktopWindow()||IsIconic(hwnd))return false;
        var name=new StringBuilder(128);GetClassName(hwnd,name,name.Capacity);
        if(name.ToString()=="WorkerW"||name.ToString()=="Progman"||name.ToString()=="Shell_TrayWnd")return false;
        // A maximized decorated window is not fullscreen, even with auto-hide taskbar.
        if((GetWindowLong(hwnd,-16)&0x00C00000)!=0)return false;
        Rect r;var m=new MonitorInfo();m.Size=Marshal.SizeOf(typeof(MonitorInfo));
        if(!GetWindowRect(hwnd,out r)||!GetMonitorInfo(MonitorFromWindow(hwnd,2),ref m))return false;
        return Covers(r.Left,r.Top,r.Right-r.Left,r.Bottom-r.Top,m.Bounds.Left,m.Bounds.Top,m.Bounds.Right-m.Bounds.Left,m.Bounds.Bottom-m.Bounds.Top);
    }
    [StructLayout(LayoutKind.Sequential)]struct Rect{public int Left,Top,Right,Bottom;}
    [StructLayout(LayoutKind.Sequential)]struct MonitorInfo{public int Size;public Rect Bounds,Work;public uint Flags;}
    [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]static extern IntPtr GetShellWindow();
    [DllImport("user32.dll")]static extern IntPtr GetDesktopWindow();
    [DllImport("user32.dll")]static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr h,StringBuilder name,int count);
    [DllImport("user32.dll")]static extern int GetWindowLong(IntPtr h,int index);
    [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,out Rect r);
    [DllImport("user32.dll")]static extern IntPtr MonitorFromWindow(IntPtr h,uint flags);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern bool GetMonitorInfo(IntPtr h,ref MonitorInfo info);

    static bool X11Active(){
        var d=XOpenDisplay(IntPtr.Zero);if(d==IntPtr.Zero)return false;
        // A foreground window can close between the two property reads.
        // Handle BadWindow on our connection without replacing other clients' handling.
        IntPtr previous=IntPtr.Zero;bool failed=false;
        XErrorHandler handler=(display,error)=>{
            if(display==d){failed=true;return 0;}
            if(previous!=IntPtr.Zero)return ((XErrorHandler)Marshal.GetDelegateForFunctionPointer(previous,typeof(XErrorHandler)))(display,error);
            return 0;
        };
        previous=XSetErrorHandler(Marshal.GetFunctionPointerForDelegate(handler));
        try{
            var active=Property(d,XDefaultRootWindow(d),"_NET_ACTIVE_WINDOW");
            if(active.Length==0||active[0]==IntPtr.Zero)return false;
            var full=XInternAtom(d,"_NET_WM_STATE_FULLSCREEN",true);
            foreach(var atom in Property(d,active[0],"_NET_WM_STATE"))if(atom==full&&full!=IntPtr.Zero&&!failed)return true;
            return false;
        }finally{XSync(d,false);XSetErrorHandler(previous);XCloseDisplay(d);GC.KeepAlive(handler);}
    }
    static IntPtr[] Property(IntPtr d,IntPtr w,string name){
        IntPtr data,type,count,after;int format;
        int status=XGetWindowProperty(d,w,XInternAtom(d,name,true),IntPtr.Zero,new IntPtr(64),false,IntPtr.Zero,out type,out format,out count,out after,out data);
        try{
            if(status!=0||format!=32||data==IntPtr.Zero)return new IntPtr[0];
            var values=new IntPtr[(int)count];for(int i=0;i<values.Length;i++)values[i]=Marshal.ReadIntPtr(data,i*IntPtr.Size);return values;
        }finally{if(data!=IntPtr.Zero)XFree(data);}
    }
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]delegate int XErrorHandler(IntPtr display,IntPtr error);
    [DllImport("libX11.so.6")]static extern IntPtr XSetErrorHandler(IntPtr handler);
    [DllImport("libX11.so.6")]static extern int XSync(IntPtr display,bool discard);
    [DllImport("libX11.so.6")]static extern IntPtr XOpenDisplay(IntPtr name);
    [DllImport("libX11.so.6")]static extern int XCloseDisplay(IntPtr d);
    [DllImport("libX11.so.6")]static extern IntPtr XDefaultRootWindow(IntPtr d);
    [DllImport("libX11.so.6",CharSet=CharSet.Ansi)]static extern IntPtr XInternAtom(IntPtr d,string name,bool onlyExisting);
    [DllImport("libX11.so.6")]static extern int XGetWindowProperty(IntPtr d,IntPtr w,IntPtr prop,IntPtr offset,IntPtr length,bool delete,IntPtr req,out IntPtr type,out int format,out IntPtr count,out IntPtr after,out IntPtr data);
    [DllImport("libX11.so.6")]static extern int XFree(IntPtr data);

    const string CG="/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics",CF="/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
    [StructLayout(LayoutKind.Sequential)]struct CGRectangle{public double X,Y,Width,Height;}
    static bool MacActive(){
        IntPtr windows=CGWindowListCopyWindowInfo(1|16,0);if(windows==IntPtr.Zero)return false;
        IntPtr layer=Key("kCGWindowLayer"),pidKey=Key("kCGWindowOwnerPID"),bounds=Key("kCGWindowBounds");
        try{
            uint[] displays=new uint[32];uint count;if(CGGetActiveDisplayList(32,displays,out count)!=0)return false;
            for(long i=0;i<CFArrayGetCount(windows).ToInt64();i++){
                IntPtr item=CFArrayGetValueAtIndex(windows,new IntPtr(i));
                if(Number(item,layer)!=0||Number(item,pidKey)==Process.GetCurrentProcess().Id)continue;
                CGRectangle r;IntPtr value=CFDictionaryGetValue(item,bounds);
                if(value==IntPtr.Zero||!CGRectMakeWithDictionaryRepresentation(value,out r)||r.Width<100||r.Height<100)continue;
                for(int j=0;j<count;j++){var s=CGDisplayBounds(displays[j]);if(Covers(r.X,r.Y,r.Width,r.Height,s.X,s.Y,s.Width,s.Height))return true;}
                return false; // frontmost ordinary window is not fullscreen
            }
            return false;
        }finally{CFRelease(layer);CFRelease(pidKey);CFRelease(bounds);CFRelease(windows);}
    }
    static IntPtr Key(string name){return CFStringCreateWithCString(IntPtr.Zero,name,0x08000100);}
    static int Number(IntPtr dict,IntPtr key){int n=0;var value=CFDictionaryGetValue(dict,key);if(value!=IntPtr.Zero)CFNumberGetValue(value,9,out n);return n;}
    [DllImport(CG)]static extern IntPtr CGWindowListCopyWindowInfo(uint options,uint relative);
    [DllImport(CG)]static extern int CGGetActiveDisplayList(uint capacity,uint[] displays,out uint count);
    [DllImport(CG)]static extern CGRectangle CGDisplayBounds(uint display);
    [DllImport(CG)][return:MarshalAs(UnmanagedType.I1)]static extern bool CGRectMakeWithDictionaryRepresentation(IntPtr dict,out CGRectangle rect);
    [DllImport(CF)]static extern IntPtr CFStringCreateWithCString(IntPtr allocator,string text,uint encoding);
    [DllImport(CF)]static extern IntPtr CFArrayGetCount(IntPtr array);
    [DllImport(CF)]static extern IntPtr CFArrayGetValueAtIndex(IntPtr array,IntPtr index);
    [DllImport(CF)]static extern IntPtr CFDictionaryGetValue(IntPtr dict,IntPtr key);
    [DllImport(CF)][return:MarshalAs(UnmanagedType.I1)]static extern bool CFNumberGetValue(IntPtr number,int type,out int value);
    [DllImport(CF)]static extern void CFRelease(IntPtr value);
}
}
