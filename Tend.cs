using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Tend")]
[assembly: AssemblyCompany("Useful Quiet")]
[assembly: AssemblyProduct("Tend")]
[assembly: AssemblyVersion("0.1.4.0")]
[assembly: AssemblyFileVersion("0.1.4.0")]

static class Program {
    [DllImport("kernel32.dll")] internal static extern ulong GetTickCount64();
    [STAThread] static void Main(string[] args) {
        DpiSupport.Enable();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        try {
            int parent=0;int i=Array.IndexOf(args,"--parent");if(i>=0&&i+1<args.Length)int.TryParse(args[i+1],out parent);
            if(args.Contains("--remove")){Installer.Remove(int.Parse(args[1]));return;}
            if(args.Contains("--uninstall")){Installer.BeginUninstall();return;}
            if(args.Contains("--install")||(!Installer.RunningInstalled&&!args.Contains("--run"))){
                if(args.Contains("--quiet")||MessageBox.Show("Install Tend for your Windows account?","Tend",MessageBoxButtons.YesNo,MessageBoxIcon.Question)==DialogResult.Yes)Installer.Install(args.Contains("--quiet"),parent);
                return;
            }
            bool first;
            using(var m=new Mutex(true,@"Local\UsefulQuiet-Tend",out first)){
                if(!first)return;
                using(var context=new TendContext())Application.Run(context);
            }
        }catch(Exception ex){MessageBox.Show("Tend could not complete the operation.\n"+ex.Message,"Tend",MessageBoxButtons.OK,MessageBoxIcon.Error);}
    }
}

sealed class TendContext:ApplicationContext {
    readonly Preferences prefs;
    readonly TimerEngine engine;
    readonly TendForm widget;
    readonly TrayIcon tray;
    readonly ContextMenuStrip menu;
    readonly System.Windows.Forms.Timer tick;
    readonly Icon appIcon;
    bool quitting, dirty, saveFailed;
    public TendContext(){
        prefs=Preferences.Load(Preferences.FilePath);
        engine=new TimerEngine(()=>unchecked((long)Program.GetTickCount64()),prefs.FocusMinutes,prefs.BreakMinutes);
        appIcon=Icon.ExtractAssociatedIcon(Application.ExecutablePath)??SystemIcons.Application;
        widget=new TendForm(this,prefs,appIcon);
        menu=new ContextMenuStrip{ShowImageMargin=false,BackColor=TendStyle.Panel,ForeColor=TendStyle.Ink,Renderer=new TendRenderer(),AutoClose=true};
        menu.Items.Add("Show / hide widget",null,(s,e)=>Toggle());
        menu.Items.Add("Settings",null,(s,e)=>Settings());
        menu.Items.Add("Check for updates",null,async(s,e)=>{Show();await GitHubUpdater.CheckAsync(widget);});
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Tend "+Assembly.GetExecutingAssembly().GetName().Version.ToString(3)).Enabled=false;
        menu.Items.Add("Exit Tend",null,(s,e)=>Quit());
        tray=new TrayIcon(appIcon,menu,Show);
        tick=new System.Windows.Forms.Timer{Interval=125};tick.Tick+=(s,e)=>Refresh();tick.Start();
        widget.FormClosing+=(s,e)=>{if(!quitting&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;widget.Hide();Save();}else Save();};
        SystemEvents.DisplaySettingsChanged+=DisplayChanged;
        SystemEvents.PowerModeChanged+=PowerChanged;
        widget.Show();widget.Recover();Refresh();
    }
    void DisplayChanged(object s,EventArgs e){Post(()=>widget.Recover());}
    void PowerChanged(object s,PowerModeChangedEventArgs e){if(e.Mode==PowerModes.Resume)Post(Refresh);}
    void Post(Action action){if(!quitting&&!widget.IsDisposed&&widget.IsHandleCreated)try{widget.BeginInvoke(action);}catch(InvalidOperationException){}}
    public void Show(){if(quitting)return;widget.Recover();widget.Show();widget.Activate();Refresh();}
    public void Hide(){widget.Hide();Save();}
    void Toggle(){if(widget.Visible)Hide();else Show();}
    public void ShowMenu(Control anchor){if(menu.Visible){menu.Close();return;}menu.Show(anchor,new Point(0,anchor.Height));}
    public void UpdateLabel(string text){prefs.TaskLabel=text;dirty=true;}
    public void Moved(){if(!widget.Visible||widget.WindowState!=FormWindowState.Normal)return;prefs.X=widget.Left;prefs.Y=widget.Top;prefs.HasPosition=true;dirty=true;}
    public void Save(){if(!dirty)return;try{prefs.Save(Preferences.FilePath);dirty=false;saveFailed=false;}catch{if(!saveFailed){saveFailed=true;MessageBox.Show(widget,"Tend could not save local preferences. They will be retried.","Tend",MessageBoxButtons.OK,MessageBoxIcon.Warning);}}}
    public void Refresh(){
        if(quitting)return;
        if(engine.Tick()&&prefs.Notify)tray.Notify(engine.Completed.Value);
        widget.Render(engine);
        int interval=widget.FastArtwork?33:125;if(tick.Interval!=interval)tick.Interval=interval;
        if(dirty)Save();
    }
    public void Select(Phase phase){Refresh();engine.Select(phase);Refresh();}
    public void Primary(){if(engine.State==TimerState.Running){if(engine.Pause()&&prefs.Notify)tray.Notify(engine.Completed.Value);}else engine.Start();Refresh();}
    public void Reset(){Refresh();engine.Reset();Refresh();}
    public void Settings(){
        Show();using(var dlg=new SettingsForm(prefs)){
            if(dlg.ShowDialog(widget)!=DialogResult.OK)return;
            try{if(dlg.Startup!=Installer.Startup)Installer.ToggleStartup();}catch(Exception ex){MessageBox.Show(widget,"Startup setting could not be changed.\n"+ex.Message,"Tend");return;}
            prefs.FocusMinutes=dlg.FocusMinutes;prefs.BreakMinutes=dlg.Break;prefs.Notify=dlg.Notifications;prefs.AnimationStyle=dlg.AnimationStyle;engine.Configure(dlg.FocusMinutes,dlg.Break);dirty=true;Save();Refresh();
        }
    }
    public void Quit(){if(quitting)return;Save();quitting=true;tick.Stop();widget.Close();ExitThread();}
    protected override void Dispose(bool disposing){if(disposing){SystemEvents.DisplaySettingsChanged-=DisplayChanged;SystemEvents.PowerModeChanged-=PowerChanged;tick.Dispose();tray.Dispose();menu.Dispose();widget.Dispose();appIcon.Dispose();}base.Dispose(disposing);}
}

