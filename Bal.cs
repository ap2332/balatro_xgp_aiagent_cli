using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading;
using System.Linq;
using System.IO;
using System.Text;
using System.Reflection;
[assembly:AssemblyVersion("0.6.1.0")]
partial class Bal {
    [StructLayout(LayoutKind.Sequential)] struct Rect { public int left,top,right,bottom; }
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h,out Rect r);
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h,ref Point p);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x,int y);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point p);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h,int flag);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr mode);
    [DllImport("user32.dll")] static extern void mouse_event(uint flags,uint x,uint y,uint data,UIntPtr extra);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern int GetPackageFamilyName(IntPtr process,ref uint size,StringBuilder name);
    const string Family="PlayStack.Balatro_3wcqaesafpzfy";
    static IntPtr win;
    static Rectangle view;
    static void Check(bool ok,string reason) { if(!ok) throw new Exception(reason); }
    [DllImport("advapi32.dll")]
    static extern bool GetTokenInformation(IntPtr token,int kind,out int value,int size,out int needed);
    static bool RestrictedSession(){
        int flag,size;
        using(var identity=System.Security.Principal.WindowsIdentity.GetCurrent()){
            if(GetTokenInformation(identity.Token,29,out flag,4,out size)&&flag!=0)return true;
        }
        return Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)
            .IndexOf(@"\AC\#!sandbox.",StringComparison.OrdinalIgnoreCase)>=0;
    }
    static void CheckVisibility(bool visible){
        if(!visible&&RestrictedSession())throw new UnauthorizedAccessException("SANDBOX_RESTRICTED");
    }
    static bool Match(Process p) {
        try {
            uint n=256;
            var name=new StringBuilder((int)n);
            return p.MainWindowHandle!=IntPtr.Zero && GetPackageFamilyName(p.Handle,ref n,name)==0 &&
                name.ToString().Equals(Family,StringComparison.OrdinalIgnoreCase);
        } catch { return false; }
    }
    static Rectangle Bounds() {
        Rect r; Point p=new Point();
        Check(GetClientRect(win,out r) && ClientToScreen(win,ref p),"Window unavailable");
        Check(r.right>=960 && Math.Abs(r.right*9-r.bottom*16)<=16,"Requires a 16:9 client, at least 960x540");
        return new Rectangle(p.X,p.Y,r.right,r.bottom);
    }
    static void Guard() {
        Check(GetAsyncKeyState(27)>=0 && GetForegroundWindow()==win && Bounds()==view,"Stopped: Escape, focus or geometry changed");
    }
    static Point At(int x,int y) {
        Check(x>=0 && x<1920 && y>=0 && y<1080,"Outside game");
        return new Point(view.Left+x*view.Width/1920,view.Top+y*view.Height/1080);
    }
    static void Move(int x,int y) {
        Guard(); var p=At(x,y);
        Check(GetAncestor(WindowFromPoint(p),2)==win && SetCursorPos(p.X,p.Y),"Obstructed target");
        Thread.Sleep(45); Guard();
        Check(System.Windows.Forms.Cursor.Position==p && GetAncestor(WindowFromPoint(p),2)==win,"Pointer moved");
    }
    static void Click(int x,int y,bool right) {
        Move(x,y);
        mouse_event(right?8u:2u,0,0,0,UIntPtr.Zero);
        try { Thread.Sleep(48); } finally { mouse_event(right?16u:4u,0,0,0,UIntPtr.Zero); }
        Thread.Sleep(110);
    }
    static Bitmap Frame() {
        Guard();
        using(var b=new Bitmap(view.Width,view.Height)) {
            using(var g=Graphics.FromImage(b)) g.CopyFromScreen(view.Location,Point.Empty,view.Size);
            Guard(); return new Bitmap(b,1920,1080);
        }
    }
}
