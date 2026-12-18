using System;
using System.Drawing;
using System.IO;
static class TimerRegression {
 static int count;
 static void Check(bool value,string name){if(!value)throw new Exception(name);count++;}
 static int Main(){
  string dir=Path.Combine(Path.GetTempPath(),"TendTest-"+Guid.NewGuid().ToString("N"));
  try{
   long now=0;var t=new TimerEngine(()=>now,25,5);
   Check(t.State==TimerState.Idle&&t.Remaining==1500000&&t.Phase==Phase.Focus,"defaults");
   t.Start();now=10000;t.Start();Check(t.Remaining==1490000,"duplicate start");
   t.Pause();now=30000;Check(t.Remaining==1490000&&t.State==TimerState.Paused,"pause");
   t.Configure(1,2);Check(t.Remaining==1490000,"active config");
   t.Start();now+=1489999;Check(!t.Tick()&&t.Remaining==1,"no early completion");
   now++;Check(t.Tick()&&t.Completed==Phase.Focus&&t.Phase==Phase.Break&&t.Remaining==0&&t.State==TimerState.Idle,"completion");
   now+=900000;Check(!t.Tick()&&t.State==TimerState.Idle,"no auto repeat");
   t.Start();Check(t.Remaining==120000&&t.Completed==null,"next phase");
   now+=120000;Check(t.Pause()&&t.Completed==Phase.Break&&t.Phase==Phase.Focus,"pause at expiry");
   Check(!t.Tick(),"once");t.Start();now+=3000;t.Reset();Check(t.Remaining==60000&&t.State==TimerState.Idle,"reset");t.Reset();Check(t.State==TimerState.Idle,"repeat reset");
   t.Select(Phase.Break);Check(t.Remaining==120000,"manual phase");t.Start();t.Select(Phase.Focus);Check(t.Phase==Phase.Break,"cannot change active phase");
   now+=800000;Check(t.Tick()&&!t.Tick(),"sleep jump");
   foreach(int n in new[]{-1,0,181,Int32.MaxValue})Check(!TimerEngine.Valid(n),"invalid");
   Check(TimerEngine.Valid(1)&&TimerEngine.Valid(180),"boundary");
   Check(TimerEngine.Format(1)=="00:01"&&TimerEngine.Format(0)=="00:00"&&TimerEngine.Format(10800000)=="3:00:00","format");
   string path=Path.Combine(dir,"prefs.json");var p=Preferences.Load(path);Check(p.FocusMinutes==25&&p.BreakMinutes==5&&!p.Notify&&p.TaskLabel=="","prefs defaults");
   p.FocusMinutes=7;p.BreakMinutes=3;p.TaskLabel="test";p.Notify=true;p.X=-30;p.Y=50;p.HasPosition=true;p.Save(path);
   p=Preferences.Load(path);Check(p.FocusMinutes==7&&p.TaskLabel=="test"&&p.Notify&&p.X==-30&&p.HasPosition,"persist");
   p.TaskLabel="new";p.Save(path);Check(Preferences.Load(path).TaskLabel=="new","atomic replace");
   File.WriteAllText(path,"invalid");Check(Preferences.Load(path).FocusMinutes==25,"malformed recovery");
   var area=new Rectangle(0,0,1920,1080);var fitted=DpiSupport.Fit(new Rectangle(-500,2000,320,290),area);
   Check(area.Contains(fitted),"placement recovery");Check(DpiSupport.Scale(96,96,144)==144,"DPI scaling");
   // Layout slots remain bounded and disjoint at representative Windows DPI settings.
   foreach(int dpi in new[]{96,120,144,192}){
    var canvas=new Rectangle(0,0,DpiSupport.Scale(TendStyle.WidgetSize.Width,96,dpi),DpiSupport.Scale(TendStyle.WidgetSize.Height,96,dpi));
    for(int i=0;i<TendStyle.WidgetRects.Length;i++){
     var a=DpiSupport.ScaleRect(TendStyle.WidgetRects[i],96,dpi);Check(canvas.Contains(a),"widget slot bounded");
     for(int j=i+1;j<TendStyle.WidgetRects.Length;j++)Check(!a.IntersectsWith(DpiSupport.ScaleRect(TendStyle.WidgetRects[j],96,dpi)),"widget slots disjoint");
    }
   }
   Check(TendStyle.Panel.ToArgb()==Color.FromArgb(37,41,35).ToArgb()&&TendStyle.Sage.ToArgb()==Color.FromArgb(155,180,125).ToArgb(),"Tempo earth palette");
   Check(TendStyle.PhaseColor(Phase.Focus)==TendStyle.Sage&&TendStyle.PhaseColor(Phase.Break)==TendStyle.Ochre,"phase accents");
   Check(DpiSupport.DialogDpi(TendStyle.WidgetSize,new Rectangle(0,0,320,300),192)==96,"small display fit");
   Console.WriteLine("Passed "+count+" timer/preferences/display/style checks.");return 0;
  }catch(Exception e){Console.Error.WriteLine(e);return 1;}finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
 }
}
