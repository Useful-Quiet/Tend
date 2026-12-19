using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// Solid earth-tone palette and rounded controls based on Tempo 0.6.0.
static class TendStyle {
    internal static readonly Color Panel=Color.FromArgb(37,41,35), Ink=Color.FromArgb(244,244,247),
        Sage=Color.FromArgb(155,180,125), Ochre=Color.FromArgb(216,172,100), Dark=Color.FromArgb(24,30,28);
    internal static readonly Color Card=Mix(Panel,Ink,.07), Line=Mix(Panel,Ink,.13), Dim=Mix(Panel,Ink,.83);
    internal static readonly Size WidgetSize=new Size(320,300), SettingsSize=new Size(340,291);
    internal static readonly Rectangle CountdownPane=new Rectangle(16,96,288,106);
    internal static readonly Rectangle[] WidgetRects={
        new Rectangle(15,8,204,35),new Rectangle(235,10,29,29),new Rectangle(270,10,34,29),
        new Rectangle(16,53,141,34),new Rectangle(163,53,141,34),
        new Rectangle(24,101,272,73),new Rectangle(24,174,272,23),
        new Rectangle(16,211,288,34),new Rectangle(16,255,141,34),new Rectangle(163,255,141,34)
    };
    internal static Color Mix(Color a,Color b,double t){return Color.FromArgb((int)(a.R+(b.R-a.R)*t),(int)(a.G+(b.G-a.G)*t),(int)(a.B+(b.B-a.B)*t));}
    internal static Font Font(float points,FontStyle style,int dpi){return new Font("Segoe UI Variable Text",points*dpi/72f,style,GraphicsUnit.Pixel);}
    internal static GraphicsPath Rounded(Rectangle r,int radius){
        var path=new GraphicsPath();int d=Math.Min(Math.Min(r.Width,r.Height),Math.Max(2,radius*2));
        if(d<2){path.AddRectangle(r);return path;}
        path.AddArc(r.Left,r.Top,d,d,180,90);path.AddArc(r.Right-d,r.Top,d,d,270,90);
        path.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);path.AddArc(r.Left,r.Bottom-d,d,d,90,90);path.CloseFigure();return path;
    }
    internal static void Fill(Graphics g,Rectangle r,Color c,int radius){if(r.Width<=0||r.Height<=0)return;using(var b=new SolidBrush(c))using(var p=Rounded(r,radius))g.FillPath(b,p);}
    internal static Color PhaseColor(Phase phase){return phase==Phase.Focus?Sage:Ochre;}
}

sealed class TendRenderer:ToolStripProfessionalRenderer {
    public TendRenderer():base(new TendColors()){RoundedEdges=false;}
    sealed class TendColors:ProfessionalColorTable {
        public override Color MenuItemSelected{get{return TendStyle.Card;}}
        public override Color MenuItemBorder{get{return TendStyle.Line;}}
        public override Color ToolStripDropDownBackground{get{return TendStyle.Panel;}}
        public override Color ImageMarginGradientBegin{get{return TendStyle.Panel;}}
        public override Color ImageMarginGradientMiddle{get{return TendStyle.Panel;}}
        public override Color ImageMarginGradientEnd{get{return TendStyle.Panel;}}
        public override Color MenuBorder{get{return TendStyle.Line;}}
        public override Color SeparatorDark{get{return TendStyle.Line;}}
        public override Color SeparatorLight{get{return TendStyle.Panel;}}
    }
}
sealed class TendButton:Button {
    Color tint=TendStyle.Card,textColor=TendStyle.Ink;
    bool hot,pressed;
    public bool TitleLike {get;set;}
    public TendButton(){FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;BackColor=TendStyle.Panel;ForeColor=TendStyle.Ink;UseVisualStyleBackColor=false;Cursor=Cursors.Hand;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.SupportsTransparentBackColor,true);}
    public void SetTone(Color fill,Color text){if(tint==fill&&textColor==text)return;tint=fill;textColor=text;Invalidate();}
    protected override void OnMouseEnter(EventArgs e){hot=true;Invalidate();base.OnMouseEnter(e);}
    protected override void OnMouseLeave(EventArgs e){hot=false;pressed=false;Invalidate();base.OnMouseLeave(e);}
    protected override void OnMouseDown(MouseEventArgs e){if(e.Button==MouseButtons.Left)pressed=true;Invalidate();base.OnMouseDown(e);}
    protected override void OnMouseUp(MouseEventArgs e){pressed=false;Invalidate();base.OnMouseUp(e);}
    protected override void OnMouseCaptureChanged(EventArgs e){pressed=false;Invalidate();base.OnMouseCaptureChanged(e);}
    protected override void OnEnabledChanged(EventArgs e){hot=pressed=false;Invalidate();base.OnEnabledChanged(e);}
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;if(BackColor==Color.Transparent)base.OnPaintBackground(e);else g.Clear(BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;
        Color fill=Enabled?(pressed?TendStyle.Mix(tint,TendStyle.Dark,.18):hot?TendStyle.Mix(tint,TendStyle.Ink,.12):tint):tint;
        Color ink=Enabled||tint!=TendStyle.Card?textColor:TendStyle.Dim;
        if(SystemInformation.HighContrast){fill=SystemColors.Control;ink=Enabled?SystemColors.ControlText:SystemColors.GrayText;}
        var r=Rectangle.Inflate(ClientRectangle,-1,-1);if(!TitleLike||hot||Focused||SystemInformation.HighContrast)TendStyle.Fill(g,r,fill,r.Height/2);
        else {int tw=Math.Min(r.Width,Math.Max(60,TextRenderer.MeasureText(Text,Font).Width+16));TendStyle.Fill(g,new Rectangle(r.Left+(r.Width-tw)/2,r.Top,tw,r.Height),TendStyle.Panel,7);}
        TextRenderer.DrawText(g,Text,Font,ClientRectangle,ink,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis);
        if(Focused&&ShowFocusCues){var f=Rectangle.Inflate(r,-3,-3);if(f.Width>2&&f.Height>2)using(var p=new Pen(SystemInformation.HighContrast?SystemColors.Highlight:textColor,2))using(var path=TendStyle.Rounded(f,f.Height/2))g.DrawPath(p,path);}
    }
}

// Stable logical positions, scaled once from 96-DPI coordinates on each display change.
abstract class TendSurface:Form {
    sealed class Slot {internal Control Control;internal Rectangle Bounds;internal float Points;internal FontStyle Style;}
    readonly List<Slot> slots=new List<Slot>();
    readonly List<Font> fonts=new List<Font>();
    readonly Size logicalSize;
    int layoutDpi;
    bool applying,ready;
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h,int a,ref int v,int s);
    [DllImport("user32.dll")] static extern bool ReleaseCapture();
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h,int m,IntPtr w,IntPtr l);
    protected TendSurface(Size size){
        logicalSize=size;Text="Tend";BackColor=TendStyle.Panel;ForeColor=TendStyle.Ink;AutoScaleMode=AutoScaleMode.None;
        FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;DoubleBuffered=true;
        ClientSize=size;
    }
    protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x80;return p;}}
    protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);int corner=2,dark=1;try{DwmSetWindowAttribute(Handle,33,ref corner,4);DwmSetWindowAttribute(Handle,20,ref dark,4);}catch{}}
    protected void Add(Control c,Rectangle bounds,float points=10,FontStyle style=FontStyle.Regular){
        c.Bounds=bounds;c.ForeColor=TendStyle.Ink;if(!(c is TextBox)&&!(c is ComboBox))c.BackColor=TendStyle.Panel;
        slots.Add(new Slot{Control=c,Bounds=bounds,Points=points,Style=style});Controls.Add(c);
    }
    protected void SetSlotFont(Control c,float points,FontStyle style){foreach(var slot in slots)if(slot.Control==c){slot.Points=points;slot.Style=style;break;}}
    protected TendButton MakeButton(string text,string name,int tab,Rectangle bounds,Action action){
        var b=new TendButton{Text=text,AccessibleName=name,TabIndex=tab};if(action!=null)b.Click+=(s,e)=>action();Add(b,bounds);return b;
    }
    protected Label MakeLabel(string text,Rectangle bounds,float points,FontStyle style,ContentAlignment align){
        var l=new Label{Text=text,TextAlign=align,AutoEllipsis=true,TabStop=false};Add(l,bounds,points,style);return l;
    }
    protected void DragFrom(Control control){
        control.MouseDown+=(s,e)=>{if(e.Button==MouseButtons.Left){ReleaseCapture();SendMessage(Handle,0xA1,new IntPtr(2),IntPtr.Zero);Recover();}};
    }
    protected void Initialize(Point location,Screen screen){ready=true;ApplyLayout(DpiSupport.MonitorDpi(screen),screen.WorkingArea,location);}
    void ApplyLayout(int dpi,Rectangle area,Point location){
        if(applying)return;applying=true;
        try{
            int target=DpiSupport.DialogDpi(logicalSize,area,dpi);
            if(target!=layoutDpi){
                SuspendLayout();try{
                    var old=new List<Font>(fonts);fonts.Clear();
                    foreach(var slot in slots){
                        slot.Control.Bounds=DpiSupport.ScaleRect(slot.Bounds,96,target);
                        var font=TendStyle.Font(slot.Points,slot.Style,target);fonts.Add(font);slot.Control.Font=font;
                        // Single-line edit controls use native text height, vertically centered in their slot.
                        var input=slot.Control;if(input is TextBox||input is ComboBox){var rect=DpiSupport.ScaleRect(slot.Bounds,96,target);input.Top=rect.Top+(rect.Height-input.Height)/2;}
                    }
                    foreach(var font in old)font.Dispose();
                    layoutDpi=target;
                }finally{ResumeLayout(false);}
            }
            Size size=new Size(DpiSupport.Scale(logicalSize.Width,96,target),DpiSupport.Scale(logicalSize.Height,96,target));
            Bounds=DpiSupport.Fit(new Rectangle(location,size),area);Invalidate();
        }finally{applying=false;}
    }
    public void Recover(){if(!ready||IsDisposed||applying)return;var screen=Screen.FromRectangle(Bounds);ApplyLayout(DpiSupport.MonitorDpi(screen),screen.WorkingArea,Location);}
    protected override void OnShown(EventArgs e){base.OnShown(e);Recover();}
    protected override void WndProc(ref Message m){
        if(m.Msg==0x02e0&&ready&&!applying&&m.LParam!=IntPtr.Zero){var suggested=DpiSupport.Suggested(m.LParam);ApplyLayout((int)(m.WParam.ToInt64()&0xffff),Screen.FromRectangle(suggested).WorkingArea,suggested.Location);m.Result=IntPtr.Zero;return;}
        base.WndProc(ref m);
    }
    protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);using(var p=new Pen(TendStyle.Line))e.Graphics.DrawRectangle(p,0,0,Math.Max(0,Width-1),Math.Max(0,Height-1));}
    protected override void Dispose(bool disposing){base.Dispose(disposing);if(disposing){foreach(var font in fonts)font.Dispose();fonts.Clear();}}
}
sealed class TendForm:TendSurface {
    readonly TendContext context;
    readonly TendButton focus,rest,primary,reset;
    readonly Label time,status;
    readonly TextBox task;
    readonly TendButton taskTitle;
    readonly Preferences prefs;
    int artLevel;
    string artStyle="Off";
    Bitmap backdrop;
    bool editing;
    string originalTask;
    public TendForm(TendContext owner,Preferences prefs,Icon icon):base(TendStyle.WidgetSize){
        context=owner;this.prefs=prefs;Icon=icon;
        var r=TendStyle.WidgetRects;
        var title=MakeLabel("Tend",r[0],12,FontStyle.Bold,ContentAlignment.MiddleLeft);DragFrom(title);title.BackColor=Color.Transparent;
        var more=MakeButton("…","Open Tend menu",0,r[1],null);more.Click+=(s,e)=>context.ShowMenu(more);
        MakeButton("×","Hide Tend widget",1,r[2],()=>context.Hide());
        focus=MakeButton("Focus","Select focus phase",2,r[3],()=>context.Select(Phase.Focus));
        rest=MakeButton("Break","Select break phase",3,r[4],()=>context.Select(Phase.Break));
        time=MakeLabel("25:00",r[5],36,FontStyle.Bold,ContentAlignment.MiddleCenter);time.AccessibleName="Remaining time";time.BackColor=TendStyle.Card;
        status=MakeLabel("Ready to focus",r[6],10,FontStyle.Regular,ContentAlignment.MiddleCenter);status.AccessibleName="Timer status";status.ForeColor=TendStyle.Dim;status.BackColor=TendStyle.Card;
        taskTitle=MakeButton("","Edit optional task",4,r[7],BeginTaskEdit);
        taskTitle.TitleLike=true;taskTitle.SetTone(TendStyle.Card,TendStyle.Ink);
        // Match Tempo's 12-point bold heading; keep a genuine keyboard-focusable button.
        SetSlotFont(taskTitle,12,FontStyle.Bold);UpdateTaskTitle(prefs.TaskLabel);
        task=new TextBox{Text=prefs.TaskLabel,TextAlign=HorizontalAlignment.Center,MaxLength=240,BackColor=TendStyle.Card,BorderStyle=BorderStyle.FixedSingle,AccessibleName="Optional current task",TabIndex=4,Visible=false};
        Add(task,r[7],12,FontStyle.Bold);task.Visible=false;
        task.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter||e.KeyCode==Keys.Escape){e.SuppressKeyPress=true;EndTaskEdit(e.KeyCode==Keys.Enter,true);}};
        task.Leave+=(s,e)=>{if(editing)EndTaskEdit(true,false);};
        primary=MakeButton("Start","Start",5,r[8],()=>context.Primary());reset=MakeButton("Reset","Reset timer",6,r[9],()=>context.Reset());
        var primaryScreen=Screen.PrimaryScreen;var area=primaryScreen.WorkingArea;var dpi=DpiSupport.MonitorDpi(primaryScreen);
        var location=prefs.HasPosition?new Point(prefs.X,prefs.Y):new Point(area.Right-DpiSupport.Scale(TendStyle.WidgetSize.Width+24,96,dpi),area.Top+DpiSupport.Scale(24,96,dpi));
        Initialize(location,Screen.FromPoint(location));
        foreach(Control c in Controls)if(c is TendButton)c.BackColor=Color.Transparent;
        SizeChanged+=(s,e)=>ClearBackdrop();
        Move+=(s,e)=>context.Moved();Resize+=(s,e)=>{if(WindowState==FormWindowState.Minimized){context.Hide();WindowState=FormWindowState.Normal;}};
    }
    void UpdateTaskTitle(string value){taskTitle.Text=String.IsNullOrWhiteSpace(value)?"Add a task":value;taskTitle.AccessibleName="Edit task: "+taskTitle.Text;taskTitle.SetTone(TendStyle.Card,String.IsNullOrWhiteSpace(value)?TendStyle.Dim:TendStyle.Ink);}
    void BeginTaskEdit(){if(editing)return;editing=true;originalTask=prefs.TaskLabel;task.Text=originalTask;taskTitle.Visible=false;task.Visible=true;task.BringToFront();task.Focus();task.SelectAll();}
    void EndTaskEdit(bool commit,bool returnFocus){if(!editing)return;editing=false;string value=commit?task.Text:originalTask;taskTitle.Visible=true;task.Visible=false;UpdateTaskTitle(value);if(commit)context.UpdateLabel(value);if(returnFocus)taskTitle.Focus();}
    void ClearBackdrop(){if(IsDisposed||Disposing)return;if(backdrop!=null){backdrop.Dispose();backdrop=null;}Invalidate(true);}
    protected override void OnPaintBackground(PaintEventArgs e){
        if(ClientSize.Width<=0||ClientSize.Height<=0){base.OnPaintBackground(e);return;}
        if(backdrop==null||backdrop.Size!=ClientSize){
            if(backdrop!=null)backdrop.Dispose();
            backdrop=new Bitmap(ClientSize.Width,ClientSize.Height);
            using(var g=Graphics.FromImage(backdrop)){
                g.Clear(TendStyle.Panel);g.ScaleTransform(ClientSize.Width/(float)TendStyle.WidgetSize.Width,ClientSize.Height/(float)TendStyle.WidgetSize.Height);
                g.SmoothingMode=SmoothingMode.AntiAlias;
                FocusArtwork.Paint(g,new Rectangle(Point.Empty,TendStyle.WidgetSize),TendStyle.CountdownPane,artStyle,artLevel,ArtPalette.Earth);
                TendStyle.Fill(g,TendStyle.CountdownPane,TendStyle.Card,12);
                TendStyle.Fill(g,new Rectangle(12,7,75,36),TendStyle.Panel,7);
            }
        }
        e.Graphics.DrawImageUnscaled(backdrop,0,0);
    }
    protected override void Dispose(bool disposing){if(disposing&&backdrop!=null){backdrop.Dispose();backdrop=null;}base.Dispose(disposing);}
    public bool FastArtwork {get;private set;}
    public void Render(TimerEngine timer){
        string style=FocusArtwork.Normalize(prefs.AnimationStyle);
        bool motion=Visible&&timer.State!=TimerState.Idle&&style!="Off"&&FocusArtwork.MotionAllowed();
        int level=FocusArtwork.VisualLevel(timer,style,motion);FastArtwork=FocusArtwork.IsGrowing(timer,style,motion);
        if(artStyle!=style||artLevel!=level){artStyle=style;artLevel=level;ClearBackdrop();}

        bool idle=timer.State==TimerState.Idle;
        if(focus.Enabled!=idle){focus.Enabled=rest.Enabled=idle;}
        focus.SetTone(timer.Phase==Phase.Focus?TendStyle.Sage:TendStyle.Card,timer.Phase==Phase.Focus?TendStyle.Dark:TendStyle.Ink);
        rest.SetTone(timer.Phase==Phase.Break?TendStyle.Ochre:TendStyle.Card,timer.Phase==Phase.Break?TendStyle.Dark:TendStyle.Ink);
        primary.SetTone(TendStyle.PhaseColor(timer.Phase),TendStyle.Dark);
        string p=timer.State==TimerState.Running?"Pause":timer.State==TimerState.Paused?"Resume":"Start";
        if(primary.Text!=p){primary.Text=p;primary.AccessibleName=p;}
        string t=TimerEngine.Format(timer.Remaining);if(time.Text!=t)time.Text=t;
        string msg=timer.Completed.HasValue?timer.Completed.Value+" complete · "+timer.Phase+" ready":timer.State==TimerState.Running?timer.Phase+" in progress":timer.State==TimerState.Paused?timer.Phase+" paused":"Ready for "+timer.Phase.ToString().ToLowerInvariant();
        if(status.Text!=msg)status.Text=msg;
    }
}
sealed class SettingsForm:TendSurface {
    readonly TextBox focus,rest;
    readonly CheckBox notifications,startup;
    readonly ComboBox animation;
    public string AnimationStyle{get{return FocusArtwork.Normalize(animation.SelectedItem as string);}}
    public int FocusMinutes{get{return Int32.Parse(focus.Text);}}public int Break{get{return Int32.Parse(rest.Text);}}public bool Notifications{get{return notifications.Checked;}}public bool Startup{get{return startup.Checked;}}
    public SettingsForm(Preferences prefs):base(TendStyle.SettingsSize){
        Text="Tend settings";var title=MakeLabel("Settings",new Rectangle(16,8,240,35),12,FontStyle.Bold,ContentAlignment.MiddleLeft);DragFrom(title);
        var close=MakeButton("×","Close settings",0,new Rectangle(290,10,34,29),()=>{DialogResult=DialogResult.Cancel;Close();});
        MakeLabel("Focus minutes (1–180)",new Rectangle(16,54,200,32),10,FontStyle.Regular,ContentAlignment.MiddleLeft);
        MakeLabel("Break minutes (1–180)",new Rectangle(16,91,200,32),10,FontStyle.Regular,ContentAlignment.MiddleLeft);
        focus=Number(prefs.FocusMinutes,"Focus minutes",1,new Rectangle(224,54,100,32));rest=Number(prefs.BreakMinutes,"Break minutes",2,new Rectangle(224,91,100,32));
        MakeLabel("Focus animation",new Rectangle(16,127,152,32),10,FontStyle.Regular,ContentAlignment.MiddleLeft);
        animation=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,BackColor=TendStyle.Card,AccessibleName="Focus animation",TabIndex=3,FlatStyle=FlatStyle.Flat};
        animation.Items.AddRange(FocusArtwork.Styles);animation.SelectedItem=FocusArtwork.DisplayStyle(prefs.AnimationStyle);Add(animation,new Rectangle(174,127,150,32));
        notifications=new CheckBox{Text="Quiet completion notifications",Checked=prefs.Notify,TabIndex=4};
        startup=new CheckBox{Text="Start with Windows",Checked=Installer.Startup,TabIndex=5};
        Add(notifications,new Rectangle(16,174,308,28));Add(startup,new Rectangle(16,205,308,28));
        var cancel=MakeButton("Cancel","Cancel settings",6,new Rectangle(16,244,149,34),null);cancel.DialogResult=DialogResult.Cancel;
        var save=MakeButton("Save","Save settings",7,new Rectangle(175,244,149,34),null);save.SetTone(TendStyle.Sage,TendStyle.Dark);save.DialogResult=DialogResult.OK;
        save.Click+=(s,e)=>{int f,b;if(!Int32.TryParse(focus.Text,out f)||!Int32.TryParse(rest.Text,out b)||!TimerEngine.Valid(f)||!TimerEngine.Valid(b)){DialogResult=DialogResult.None;MessageBox.Show(this,"Enter whole minutes between 1 and 180.","Tend");}};
        AcceptButton=save;CancelButton=cancel;
    }
    protected override void OnLoad(EventArgs e){
        var parent=Owner;var screen=parent!=null?Screen.FromControl(parent):Screen.PrimaryScreen;var area=screen.WorkingArea;
        var anchor=parent!=null?parent.Bounds:area;int dpi=DpiSupport.DialogDpi(TendStyle.SettingsSize,area,DpiSupport.MonitorDpi(screen));
        int w=DpiSupport.Scale(TendStyle.SettingsSize.Width,96,dpi),h=DpiSupport.Scale(TendStyle.SettingsSize.Height,96,dpi);
        Initialize(new Point(anchor.Left+(anchor.Width-w)/2,anchor.Top+(anchor.Height-h)/2),screen);base.OnLoad(e);
    }
    TextBox Number(int n,string name,int tab,Rectangle bounds){
        var input=new TextBox{Text=n.ToString(),MaxLength=6,AccessibleName=name,TabIndex=tab,BackColor=TendStyle.Card,BorderStyle=BorderStyle.FixedSingle};Add(input,bounds);return input;
    }
}
