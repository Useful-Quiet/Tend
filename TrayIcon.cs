using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// Native tray notification uses NIIF_NOSOUND rather than a potentially audible NotifyIcon balloon.
sealed class TrayIcon:NativeWindow,IDisposable {
    const int Callback=0x8001;
    readonly int taskbarCreated;
    readonly Icon icon;
    readonly ContextMenuStrip menu;
    readonly Action show;
    bool added;
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    struct Data {
        public int size; public IntPtr window; public uint id,flags,callback;public IntPtr icon;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)] public string tip;
        public uint state,stateMask;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=256)] public string info;
        public uint timeout;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=64)] public string title;
        public uint infoFlags; public Guid guid; public IntPtr balloonIcon;
    }
    [DllImport("shell32.dll",CharSet=CharSet.Unicode)] static extern bool Shell_NotifyIcon(uint message,ref Data data);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int RegisterWindowMessage(string msg);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr handle);
    Data Base(){return new Data{size=Marshal.SizeOf(typeof(Data)),window=Handle,id=1,icon=icon.Handle,callback=Callback,tip="Tend",info="",title=""};}
    public TrayIcon(Icon ico,ContextMenuStrip context,Action onShow) {
        icon=ico;menu=context;show=onShow;taskbarCreated=RegisterWindowMessage("TaskbarCreated");
        CreateHandle(new CreateParams());Add();
    }
    void Add(){var d=Base();d.flags=1|2|4;added=Shell_NotifyIcon(0,ref d);}
    public void Notify(Phase phase){
        if(!added)Add();var d=Base();d.flags=16;d.title=phase+" complete";d.info=phase==Phase.Focus?"Take a break when you are ready.":"Start focusing when you are ready.";d.infoFlags=0x10|1;d.timeout=5000;Shell_NotifyIcon(1,ref d);
    }
    protected override void WndProc(ref Message m){
        if(m.Msg==taskbarCreated){added=false;Add();}
        if(m.Msg==Callback){
            int e=(int)m.LParam.ToInt64();
            if(e==0x202||e==0x203)show();
            else if(e==0x205||e==0x7B){SetForegroundWindow(Handle);menu.Show(Cursor.Position);}
        }
        base.WndProc(ref m);
    }
    public void Dispose(){if(added){var d=Base();Shell_NotifyIcon(2,ref d);}DestroyHandle();}
}
