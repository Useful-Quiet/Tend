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
[assembly: AssemblyVersion("0.1.0.0")]
[assembly: AssemblyFileVersion("0.1.0.0")]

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
        menu=new ContextMenuStrip{ShowImageMargin=false,BackColor=TendForm.PanelColor,ForeColor=TendForm.Ink,Renderer=new TendRenderer()};
        menu.Items.Add("Show / hide",null,(s,e)=>Toggle());
        menu.Items.Add("Settings",null,(s,e)=>Settings());
        menu.Items.Add("Check for updates",null,async(s,e)=>{Show();await GitHubUpdater.CheckAsync(widget);});
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Tend "+Assembly.GetExecutingAssembly().GetName().Version.ToString(3)).Enabled=false;
        menu.Items.Add("Quit",null,(s,e)=>Quit());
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
    void Toggle(){if(widget.Visible){widget.Hide();Save();}else Show();}
    public void UpdateLabel(string text){prefs.TaskLabel=text;dirty=true;}
    public void Moved(){if(!widget.Visible||widget.WindowState!=FormWindowState.Normal)return;prefs.X=widget.Left;prefs.Y=widget.Top;prefs.HasPosition=true;dirty=true;}
    public void Save(){if(!dirty)return;try{prefs.Save(Preferences.FilePath);dirty=false;saveFailed=false;}catch{if(!saveFailed){saveFailed=true;MessageBox.Show(widget,"Tend could not save local preferences. They will be retried.","Tend",MessageBoxButtons.OK,MessageBoxIcon.Warning);}}}
    public void Refresh(){
        if(quitting)return;
        if(engine.Tick()&&prefs.Notify)tray.Notify(engine.Completed.Value);
        widget.Render(engine);
        if(dirty)Save();
    }
    public void Select(Phase phase){Refresh();engine.Select(phase);Refresh();}
    public void Primary(){if(engine.State==TimerState.Running){if(engine.Pause()&&prefs.Notify)tray.Notify(engine.Completed.Value);}else engine.Start();Refresh();}
    public void Reset(){Refresh();engine.Reset();Refresh();}
    public void Settings(){
        Show();using(var dlg=new SettingsForm(prefs)){
            if(dlg.ShowDialog(widget)!=DialogResult.OK)return;
            try{if(dlg.Startup!=Installer.Startup)Installer.ToggleStartup();}catch(Exception ex){MessageBox.Show(widget,"Startup setting could not be changed.\n"+ex.Message,"Tend");return;}
            prefs.FocusMinutes=dlg.FocusMinutes;prefs.BreakMinutes=dlg.Break;prefs.Notify=dlg.Notifications;engine.Configure(dlg.FocusMinutes,dlg.Break);dirty=true;Save();Refresh();
        }
    }
    public void Quit(){if(quitting)return;Save();quitting=true;tick.Stop();widget.Close();ExitThread();}
    protected override void Dispose(bool disposing){if(disposing){SystemEvents.DisplaySettingsChanged-=DisplayChanged;SystemEvents.PowerModeChanged-=PowerChanged;tick.Dispose();tray.Dispose();menu.Dispose();widget.Dispose();appIcon.Dispose();}base.Dispose(disposing);}
}

sealed class TendRenderer:ToolStripProfessionalRenderer {
    public TendRenderer():base(new TendColors()){RoundedEdges=false;}
    sealed class TendColors:ProfessionalColorTable{
        public override Color MenuItemSelected{get{return TendForm.Edge;}}
        public override Color MenuItemBorder{get{return TendForm.Sage;}}
        public override Color ToolStripDropDownBackground{get{return TendForm.PanelColor;}}
        public override Color ImageMarginGradientBegin{get{return TendForm.PanelColor;}}
        public override Color ImageMarginGradientMiddle{get{return TendForm.PanelColor;}}
        public override Color ImageMarginGradientEnd{get{return TendForm.PanelColor;}}
        public override Color MenuBorder{get{return TendForm.Edge;}}
    }
}
sealed class TendForm:Form {
    internal static readonly Color PanelColor=Color.FromArgb(37,41,35),Ink=Color.FromArgb(245,239,220),Sage=Color.FromArgb(155,180,125),Ochre=Color.FromArgb(216,172,100),Edge=Color.FromArgb(57,63,53);
    readonly TendContext context;
    readonly Button focus,rest,primary,reset;
    readonly Label time,status;
    readonly TextBox task;
    bool dragging;Point dragOffset;
    public TendForm(TendContext owner,Preferences prefs,Icon icon){
        context=owner;Icon=icon;Text="Tend";BackColor=PanelColor;ForeColor=Ink;Font=new Font("Segoe UI",10);AutoScaleMode=AutoScaleMode.Dpi;AutoScaleDimensions=new SizeF(96,96);
        FormBorderStyle=FormBorderStyle.FixedToolWindow;MaximizeBox=false;MinimizeBox=true;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;ClientSize=new Size(310,280);
        var layout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=6,Padding=new Padding(16,10,16,12),BackColor=PanelColor};
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
        foreach(int h in new[]{34,34,82,25,34,39})layout.RowStyles.Add(new RowStyle(SizeType.Absolute,h));
        var heading=new Label{Text="Tend",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,Font=new Font("Segoe UI Semibold",11),AccessibleName="Tend"};
        heading.MouseDown+=(s,e)=>{if(e.Button==MouseButtons.Left){dragging=true;dragOffset=Point.Subtract(Cursor.Position,new Size(Location));heading.Capture=true;}};
        heading.MouseMove+=(s,e)=>{if(dragging)Location=Point.Subtract(Cursor.Position,new Size(dragOffset));};
        heading.MouseUp+=(s,e)=>{dragging=false;heading.Capture=false;Recover();};
        var settings=Button("Settings",()=>context.Settings());settings.Anchor=AnchorStyles.Right|AnchorStyles.Top;settings.Width=95;settings.TabIndex=0;
        layout.Controls.Add(heading,0,0);layout.Controls.Add(settings,1,0);
        focus=Button("Focus",()=>context.Select(Phase.Focus));rest=Button("Break",()=>context.Select(Phase.Break));
        focus.TabIndex=1;rest.TabIndex=2;layout.Controls.Add(focus,0,1);layout.Controls.Add(rest,1,1);
        time=new Label{Text="25:00",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleCenter,Font=new Font("Segoe UI Semibold",36),AccessibleName="Remaining time"};
        status=new Label{Text="Ready to focus",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleCenter,AccessibleName="Timer status"};
        layout.Controls.Add(time,0,2);layout.SetColumnSpan(time,2);layout.Controls.Add(status,0,3);layout.SetColumnSpan(status,2);
        task=new TextBox{Text=prefs.TaskLabel,MaxLength=240,Dock=DockStyle.Fill,BackColor=Edge,ForeColor=Ink,BorderStyle=BorderStyle.FixedSingle,AccessibleName="Optional current task",TabIndex=3,Margin=new Padding(3,4,3,5)};
        task.TextChanged+=(s,e)=>context.UpdateLabel(task.Text);task.Tag="Optional current task";SendMessage(task.Handle,0x1501,(IntPtr)1,"Optional current task");
        layout.Controls.Add(task,0,4);layout.SetColumnSpan(task,2);
        primary=Button("Start",()=>context.Primary());reset=Button("Reset",()=>context.Reset());
        primary.TabIndex=4;reset.TabIndex=5;layout.Controls.Add(primary,0,5);layout.Controls.Add(reset,1,5);
        Controls.Add(layout);
        Location=prefs.HasPosition?new Point(prefs.X,prefs.Y):new Point(Screen.PrimaryScreen.WorkingArea.Right-Width-24,Screen.PrimaryScreen.WorkingArea.Top+24);
        Move+=(s,e)=>context.Moved();Resize+=(s,e)=>{if(WindowState==FormWindowState.Minimized){Hide();WindowState=FormWindowState.Normal;}};
    }
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h,int msg,IntPtr w,string l);
    static Button Button(string text,Action action){var b=new Button{Text=text,Dock=DockStyle.Fill,BackColor=Edge,ForeColor=Ink,FlatStyle=FlatStyle.Flat,AccessibleName=text,Margin=new Padding(3)};b.FlatAppearance.BorderColor=Edge;b.Click+=(s,e)=>action();return b;}
    public void Recover(){if(IsDisposed)return;Rectangle current=Bounds;var area=Screen.FromRectangle(current).WorkingArea;var fitted=DpiSupport.Fit(current,area);if(fitted!=current)Bounds=fitted;}
    public void Render(TimerEngine timer){
        bool idle=timer.State==TimerState.Idle;
        focus.Enabled=rest.Enabled=idle;
        focus.BackColor=timer.Phase==Phase.Focus?Sage:Edge;focus.ForeColor=timer.Phase==Phase.Focus?PanelColor:Ink;
        rest.BackColor=timer.Phase==Phase.Break?Ochre:Edge;rest.ForeColor=timer.Phase==Phase.Break?PanelColor:Ink;
        primary.BackColor=timer.Phase==Phase.Focus?Sage:Ochre;primary.ForeColor=PanelColor;
        string p=timer.State==TimerState.Running?"Pause":timer.State==TimerState.Paused?"Resume":"Start";
        if(primary.Text!=p){primary.Text=p;primary.AccessibleName=p;}
        string t=TimerEngine.Format(timer.Remaining);if(time.Text!=t)time.Text=t;
        string msg=timer.Completed.HasValue?timer.Completed.Value+" complete · "+timer.Phase+" ready":timer.State==TimerState.Running?timer.Phase+" in progress":timer.State==TimerState.Paused?timer.Phase+" paused":"Ready for "+timer.Phase.ToString().ToLowerInvariant();
        if(status.Text!=msg)status.Text=msg;
    }
}
sealed class SettingsForm:Form {
    readonly TextBox focus,rest;
    readonly CheckBox notifications,startup;
    public int FocusMinutes {get{return Int32.Parse(focus.Text);}}public int Break {get{return Int32.Parse(rest.Text);}}public bool Notifications{get{return notifications.Checked;}}public bool Startup{get{return startup.Checked;}}
    public SettingsForm(Preferences prefs){
        Text="Tend settings";Font=new Font("Segoe UI",10);BackColor=TendForm.PanelColor;ForeColor=TendForm.Ink;AutoScaleMode=AutoScaleMode.Dpi;AutoScaleDimensions=new SizeF(96,96);FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;StartPosition=FormStartPosition.CenterParent;ClientSize=new Size(330,215);
        var panel=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(15),ColumnCount=2,RowCount=5};panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,65));panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,35));foreach(int h in new[]{34,34,32,32,42})panel.RowStyles.Add(new RowStyle(SizeType.Absolute,h));
        focus=Number(prefs.FocusMinutes,"Focus minutes");rest=Number(prefs.BreakMinutes,"Break minutes");
        panel.Controls.Add(new Label{Text="Focus minutes (1–180)",AutoSize=true},0,0);panel.Controls.Add(focus,1,0);
        panel.Controls.Add(new Label{Text="Break minutes (1–180)",AutoSize=true},0,1);panel.Controls.Add(rest,1,1);
        notifications=new CheckBox{Text="Quiet completion notifications",Checked=prefs.Notify,AutoSize=true};startup=new CheckBox{Text="Start with Windows",Checked=Installer.Startup,AutoSize=true};
        panel.Controls.Add(notifications,0,2);panel.SetColumnSpan(notifications,2);panel.Controls.Add(startup,0,3);panel.SetColumnSpan(startup,2);
        var save=new Button{Text="Save",DialogResult=DialogResult.OK,Dock=DockStyle.Fill,BackColor=TendForm.Sage,ForeColor=TendForm.PanelColor,FlatStyle=FlatStyle.Flat};
        var cancel=new Button{Text="Cancel",DialogResult=DialogResult.Cancel,Dock=DockStyle.Fill,BackColor=TendForm.Edge,ForeColor=TendForm.Ink,FlatStyle=FlatStyle.Flat};
        save.Click+=(s,e)=>{int f,b;if(!Int32.TryParse(focus.Text,out f)||!Int32.TryParse(rest.Text,out b)||!TimerEngine.Valid(f)||!TimerEngine.Valid(b)){DialogResult=DialogResult.None;MessageBox.Show(this,"Enter whole minutes between 1 and 180.","Tend");}};
        panel.Controls.Add(save,0,4);panel.Controls.Add(cancel,1,4);AcceptButton=save;CancelButton=cancel;Controls.Add(panel);
    }
    static TextBox Number(int n,string name){return new TextBox{Text=n.ToString(),MaxLength=6,Dock=DockStyle.Top,AccessibleName=name,BackColor=TendForm.Edge,ForeColor=TendForm.Ink};}
}
