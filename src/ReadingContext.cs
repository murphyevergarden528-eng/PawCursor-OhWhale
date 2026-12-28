using System;
using System.Threading;
using System.Runtime.InteropServices;
using System.Windows.Automation;
using System.Windows.Forms;
using Point=System.Drawing.Point;

// Pull only UIA type/bounds; never request names, values, text, selected text, or key codes.
// One background request maximum: a slow/inaccessible provider cannot stall the animation.
internal sealed class ReadingContext {
    [StructLayout(LayoutKind.Sequential)] struct LastInput { public uint size,time; }
    [StructLayout(LayoutKind.Sequential)] struct GUIInfo { public int size, flags; public IntPtr active,focus,capture,menu,move,caret; public int l,t,r,b; }
    [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LastInput info);
    [DllImport("user32.dll")] static extern bool GetGUIThreadInfo(uint tid,ref GUIInfo info);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd,IntPtr unused);
    sealed class Result { public int tick; public IntPtr hwnd; public System.Windows.Rect hover,under; public bool edit; }
    volatile Result recent;
    int busy, startedAt; bool started;
    Thread worker; readonly AutoResetEvent pending=new AutoResetEvent(false);
    Action job; volatile bool stopping;
    void Submit(Action work) {
        if(worker==null) {
            worker=new Thread(delegate(){while(true){pending.WaitOne();if(stopping)return;var j=Interlocked.Exchange(ref job,null);if(j!=null)j();}});
            worker.IsBackground=true;worker.Name="PawCursor-role-metadata";worker.SetApartmentState(ApartmentState.MTA);worker.Start();
        }
        Interlocked.Exchange(ref job,work);pending.Set();
    }
    internal void Stop(){stopping=true;pending.Set();}
    static uint Age(int tick,int then) { return unchecked((uint)(tick-then)); }
    internal static bool FadesFor(ControlType type,System.Windows.Rect rect) {
        if(rect.IsEmpty || rect.Width<=0 || rect.Height<=0 || rect.Height>125 || rect.Width>1600) return false;
        return type==ControlType.Text || type==ControlType.Button || type==ControlType.Hyperlink ||
               type==ControlType.MenuItem || type==ControlType.ListItem || type==ControlType.TreeItem ||
               type==ControlType.TabItem || type==ControlType.CheckBox || type==ControlType.RadioButton || type==ControlType.ComboBox ||
               type==ControlType.Edit;
    }
    sealed class StationaryInput {
        uint lastStamp; int lastMotion,lastHint; bool initialized,hinted;Point lastPoint;int lastButtons;IntPtr fg;
        internal bool Update(int now,uint stamp,Point pt,int buttons,bool wheel,IntPtr foreground) {
            if(!initialized||pt!=lastPoint||buttons!=lastButtons||buttons!=0||wheel||fg!=foreground) {
                lastMotion=now;hinted=false;
            } else if(stamp!=lastStamp && Age(now,lastMotion)>=190 && foreground!=IntPtr.Zero) {
                lastHint=now;hinted=true;
            }
            initialized=true;lastStamp=stamp;lastPoint=pt;lastButtons=buttons;fg=foreground;
            return hinted && Age(now,lastHint)<1150;
        }
    }
    readonly StationaryInput hint=new StationaryInput();
    IntPtr knownWindow; int chromeChecked;bool chromium;
    bool Chromium(IntPtr fg,int now){
        if(fg==IntPtr.Zero)return false;
        if(knownWindow!=fg || Age(now,chromeChecked)>3000) {
            knownWindow=fg;chromeChecked=now;
            var cl=new System.Text.StringBuilder(96);
            chromium=GetClassName(fg,cl,cl.Capacity)>0 && cl.ToString().StartsWith("Chrome_WidgetWin_",StringComparison.Ordinal);
        }
        return chromium;
    }
    internal static bool ChromeMargin(int x,int y,int width,int height){
        return ChromeMargin(x,y,width,height,1.0);
    }
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr LoadCursor(IntPtr module,IntPtr id);
    [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr window);
    static readonly IntPtr SystemHand=LoadCursor(IntPtr.Zero,new IntPtr(32649));
    static readonly IntPtr SystemText=LoadCursor(IntPtr.Zero,new IntPtr(32513));
    static readonly IntPtr SystemArrow=LoadCursor(IntPtr.Zero,new IntPtr(32512));
    internal static bool ChromeMargin(int x,int y,int width,int height,double dpi){
        dpi=Math.Max(1,Math.Min(3,dpi));
        return width>=520*dpi && height>=300*dpi && x>=8*dpi &&
            x<=Math.Min(355*dpi,width*.27) && y>=100*dpi && y<height-40*dpi;
    }
    Point dwellPoint;int dwellSince;IntPtr dwellWin;
    bool Sidebar(IntPtr fg,int now,Point pt,Point body) {
        if(dwellWin!=fg || Math.Abs(pt.X-dwellPoint.X)>4 || Math.Abs(pt.Y-dwellPoint.Y)>4) {
            dwellSince=now;dwellPoint=pt;dwellWin=fg;return false;
        }
        NativeRect w;if(Age(now,dwellSince)<120 || !GetWindowRect(fg,out w))return false;
        double dpi=1;try{dpi=Math.Max(1,GetDpiForWindow(fg)/96.0);}catch(EntryPointNotFoundException){}
        return (ChromeMargin(pt.X-w.l,pt.Y-w.t,w.r-w.l,w.b-w.t,dpi) ||
            ChromeMargin(body.X-w.l,body.Y-w.t,w.r-w.l,w.b-w.t,dpi)) &&
            GetAncestor(WindowFromPoint(new NativePoint{x=pt.X,y=pt.Y}),2)==fg;
    }
    internal static bool ActiveEdit(bool focusedEdit,bool nativeCaret,bool recentInput) { return (focusedEdit||nativeCaret) && recentInput; }
    static bool NativeCaret(IntPtr fg) {
        GUIInfo gui=new GUIInfo{size=Marshal.SizeOf(typeof(GUIInfo))};
        uint tid=GetWindowThreadProcessId(fg,IntPtr.Zero);
        return tid!=0 && GetGUIThreadInfo(tid,ref gui) && gui.caret!=IntPtr.Zero;
    }
    internal bool ShouldFade(IntPtr cursor,Point xy,Point body){return ShouldFade(cursor,xy,body,0,false);}
    internal bool ShouldFade(IntPtr cursor,Point xy,Point body,int buttons,bool wheel) {
        int now=Environment.TickCount;IntPtr fg=GetForegroundWindow();
        LastInput input=new LastInput{size=8};bool timing=GetLastInputInfo(ref input);
        bool recently=timing && Age(now,unchecked((int)input.time))<1350;
        bool stationary=timing && hint.Update(now,input.time,xy,buttons,wheel,fg);
        if(cursor!=IntPtr.Zero && (TextHoverFade.IsTextCursor(cursor)||cursor==Cursors.Hand.Handle||cursor==SystemHand||cursor==SystemText)) return true;
        if(fg!=IntPtr.Zero && recently && NativeCaret(fg)) return true;
        bool normal=cursor==Cursors.Arrow.Handle || cursor==Cursors.Default.Handle || (cursor!=IntPtr.Zero && cursor==SystemArrow);
        if(Chromium(fg,now) && (stationary || Sidebar(fg,now,xy,body)))return true;
        if((!started||Age(now,startedAt)>=230) && Interlocked.CompareExchange(ref busy,1,0)==0) {
            started=true;startedAt=now;
            Submit(delegate {
                try {
                    Result res=Scan(fg,xy,body,delegate(Result part){
                        int at=Environment.TickCount;
                        if(GetForegroundWindow()==fg && Age(at,now)<5500){
                            var prev=recent;
                            recent=new Result{hwnd=fg,tick=at,hover=part.hover,under=part.under,edit=prev!=null && prev.hwnd==fg && Age(at,prev.tick)<900 && prev.edit};
                        }
                    });
                    int done=Environment.TickCount;
#if QA
                    Console.WriteLine("worker-ms="+Age(done,now)+" unchanged="+(GetForegroundWindow()==fg));
#endif
                    if(GetForegroundWindow()==fg && Age(done,now)<5500){res.tick=done;recent=res;}
                } catch(Exception e) {
#if QA
                    Console.WriteLine("provider error "+e.GetType().Name+": "+e.Message);
#endif
                    GC.KeepAlive(e);
                }
                finally {Interlocked.Exchange(ref busy,0);}
            });
        }
        var last=recent;
        return last!=null && last.hwnd==fg && Age(now,last.tick)<3600 &&
          ((normal && (last.hover.Contains(xy.X,xy.Y)||last.under.Contains(body.X,body.Y)))||ActiveEdit(last.edit,false,recently));
    }
    [StructLayout(LayoutKind.Sequential)] struct NativePoint { public int x,y; }
    [DllImport("user32.dll")] static extern bool ScreenToClient(IntPtr h,ref NativePoint p);
    [DllImport("user32.dll")] static extern IntPtr ChildWindowFromPointEx(IntPtr h,NativePoint p,uint skip);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(NativePoint p);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h,uint flags);
    static System.Windows.Rect ReadBounds(AutomationElement e) {
        if(e!=null && !e.Cached.IsPassword) {
            var box=e.Cached.BoundingRectangle;
            if(FadesFor(e.Cached.ControlType,box))return box;
        }
        return System.Windows.Rect.Empty;
    }
    [StructLayout(LayoutKind.Sequential)] struct NativeRect {public int l,t,r,b;}
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr h,System.Text.StringBuilder buffer,int max);
    [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,out NativeRect rect);
    static System.Windows.Rect NativeBounds(IntPtr h) {
        var cl=new System.Text.StringBuilder(128);if(GetClassName(h,cl,cl.Capacity)<=0)return System.Windows.Rect.Empty;
        string role=cl.ToString().ToUpperInvariant();
        if(role.StartsWith("WINDOWSFORMS10."))role=role.Substring(15).Split('.')[0];
        if(role!="BUTTON"&&role!="EDIT"&&role!="SYSLINK")return System.Windows.Rect.Empty;
        NativeRect b;if(!GetWindowRect(h,out b)||b.r<=b.l||b.b<=b.t||b.r-b.l>1600||b.b-b.t>125)return System.Windows.Rect.Empty;
        return new System.Windows.Rect(b.l,b.t,b.r-b.l,b.b-b.t);
    }
    internal static System.Windows.Rect Hit(IntPtr fg,Point pt) {
        var screen=new NativePoint{x=pt.X,y=pt.Y};
        var target=WindowFromPoint(screen); // layered + WS_EX_TRANSPARENT pet is skipped by Win32.
        if(target==IntPtr.Zero)return System.Windows.Rect.Empty; IntPtr root=GetAncestor(target,2); if(root==IntPtr.Zero)return System.Windows.Rect.Empty;
        var native=NativeBounds(target);if(!native.IsEmpty)return native;
        var e=AutomationElement.FromPoint(new System.Windows.Point(pt.X,pt.Y));
        var box=ReadBounds(e);
        if(!box.IsEmpty)return box;
        // UIA can return a top-level transparent Pane instead. Query the native control
        // underneath from its HWND, not the overlay and never a process or text value.
        IntPtr h=root;
        for(int n=0;n<8;n++) {
            var local=screen;if(!ScreenToClient(h,ref local))break;
            IntPtr child=ChildWindowFromPointEx(h,local,7);
            if(child==IntPtr.Zero||child==h)break;h=child;
        }
        box=ReadBounds(AutomationElement.FromHandle(h));
        return box.Contains(pt.X,pt.Y)?box:System.Windows.Rect.Empty;
    }
    static Result Sample(IntPtr fg,Point xy,Point body) {return Scan(fg,xy,body,null);}
    static Result Scan(IntPtr fg,Point xy,Point body,Action<Result> notify) {
        var r=new Result{hwnd=fg,tick=Environment.TickCount,hover=System.Windows.Rect.Empty,under=System.Windows.Rect.Empty};
        var cache=new CacheRequest();cache.AutomationElementMode=AutomationElementMode.None;
        cache.Add(AutomationElement.ControlTypeProperty);cache.Add(AutomationElement.IsPasswordProperty);
        cache.Add(AutomationElement.BoundingRectangleProperty);
        using(cache.Activate()) {
            r.under=Hit(fg,body);if(notify!=null)notify(r);
            r.hover=r.under.Contains(xy.X,xy.Y)?r.under:Hit(fg,xy);if(notify!=null)notify(r);
            var focus=fg==IntPtr.Zero?null:AutomationElement.FocusedElement;
            r.edit=focus!=null && (focus.Cached.IsPassword || focus.Cached.ControlType==ControlType.Edit);
        }
        return r;
    }
    internal static void Verify() {
        var input=new StationaryInput();var pt=new Point(20,90);var hwnd=new IntPtr(1);
        if(input.Update(100,90,pt,0,false,hwnd)||input.Update(130,125,pt,0,true,hwnd)
            || !input.Update(420,415,pt,0,false,hwnd)||input.Update(1650,415,pt,0,false,hwnd)
            ||input.Update(1700,1695,new Point(21,90),0,false,hwnd)||input.Update(2000,1980,pt,1,false,hwnd)
            ||!ChromeMargin(100,130,900,700)||!ChromeMargin(310,225,1600,1100,1.25)||ChromeMargin(750,250,1600,1100,1.25)||ChromeMargin(500,130,900,700)||ChromeMargin(100,40,900,700)) throw new Exception("sidebar or stationary session input filter");
        var sm=new System.Windows.Rect(30,40,250,35);
        foreach(var t in new[]{ControlType.Button,ControlType.MenuItem,ControlType.Text,ControlType.Hyperlink,ControlType.ListItem,ControlType.TreeItem,ControlType.Edit})
            if(!FadesFor(t,sm))throw new Exception("menu/label missed");
        if(FadesFor(ControlType.Pane,sm)||FadesFor(ControlType.Document,sm)||FadesFor(ControlType.Text,new System.Windows.Rect(0,0,1800,1000))
          || ActiveEdit(true,false,false) || ActiveEdit(false,false,true) || !ActiveEdit(true,false,true)||!ActiveEdit(false,true,true))throw new Exception("reading focus gates");
    }
}
