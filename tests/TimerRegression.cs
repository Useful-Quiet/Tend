using System;
using System.Drawing;
using System.IO;
static class TimerRegression {
 static int count;
 static void Check(bool value,string name){if(!value)throw new Exception(name);count++;}
 static Bitmap ArtBitmap(string style,int level,ArtPalette palette){
  var b=new Bitmap(TendStyle.WidgetSize.Width,TendStyle.WidgetSize.Height);
  using(var g=Graphics.FromImage(b)){g.Clear(TendStyle.Panel);FocusArtwork.Paint(g,new Rectangle(Point.Empty,TendStyle.WidgetSize),TendStyle.CountdownPane,style,level,palette);}return b;
 }
 static int Changed(Bitmap b){int n=0;for(int y=0;y<b.Height;y++)for(int x=0;x<b.Width;x++)if(b.GetPixel(x,y).ToArgb()!=TendStyle.Panel.ToArgb())n++;return n;}
 static bool Equal(Bitmap a,Bitmap b){for(int y=0;y<a.Height;y++)for(int x=0;x<a.Width;x++)if(a.GetPixel(x,y).ToArgb()!=b.GetPixel(x,y).ToArgb())return false;return true;}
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
   // Recoloring does not mutate progress; duration changes during a session do not rescale artwork.
   long clock=0;var aTimer=new TimerEngine(()=>clock,1,1);
   Check(FocusArtwork.Level(aTimer,"Vines",true)==0,"idle art clear");
   aTimer.Start();Check(FocusArtwork.Level(aTimer,"Vines",true)==1000,"start full");
   clock=15000;Check(FocusArtwork.Level(aTimer,"Vines",true)==750,"quarter elapsed");
   Check(FocusArtwork.Level(aTimer,"Off",true)==0&&FocusArtwork.Level(aTimer,"Vines",false)==0,"off and reduced motion");
   aTimer.Pause();clock+=90000;Check(FocusArtwork.Level(aTimer,"Crystals",true)==750,"paused frozen");
   aTimer.Configure(2,1);Check(FocusArtwork.Level(aTimer,"Vines",true)==750,"configuration does not rescale active art");
   aTimer.Start();clock+=15000;Check(FocusArtwork.Level(aTimer,"Crystals",true)==500,"resume from true progress");
   clock+=30000;Check(aTimer.Tick()&&FocusArtwork.Level(aTimer,"Vines",true)==0,"completion clears");
   aTimer.Start();Check(FocusArtwork.Level(aTimer,"Crystals",true)==0,"break has no art");
   aTimer.Reset();aTimer.Select(Phase.Focus);aTimer.Start();clock+=10000;aTimer.Reset();Check(FocusArtwork.Level(aTimer,"Crystals",true)==0,"reset clears");
   Check(FocusArtwork.Normalize(null)=="Off"&&FocusArtwork.Normalize("unknown")=="Off","safe style fallback");
   var pref=new Preferences();Check(pref.AnimationStyle=="Off","upgrade default off");
   File.WriteAllText(path,"{\"FocusMinutes\":9,\"BreakMinutes\":4,\"TaskLabel\":\"old\"}");
   var old=Preferences.Load(path);Check(old.AnimationStyle=="Off"&&old.FocusMinutes==9&&old.TaskLabel=="old","old preference migration");
   old.AnimationStyle="Crystals";old.Save(path);Check(Preferences.Load(path).AnimationStyle=="Crystals","animation persists");
   old.AnimationStyle="other";old.Save(path);Check(Preferences.Load(path).AnimationStyle=="Off","unknown preference safe");
   var canvas2=new Rectangle(Point.Empty,TendStyle.WidgetSize);var pane=TendStyle.CountdownPane;
   Check(pane.Contains(TendStyle.WidgetRects[5])&&pane.Contains(TendStyle.WidgetRects[6]),"countdown/status protected");
   foreach(string style in new[]{"Vines","Crystals"}){
    using(var empty=ArtBitmap(style,0,null))
    using(var mid=ArtBitmap(style,500,null))
    using(var full=ArtBitmap(style,1000,null))
    using(var repeat=ArtBitmap(style,1000,null))
    using(var alternate=ArtBitmap(style,1000,new ArtPalette(Color.Black,Color.Blue,Color.Cyan,Color.Yellow,Color.Green,Color.Purple))){
     int ePix=Changed(empty),mPix=Changed(mid),fPix=Changed(full);
     Check(ePix==0&&mPix>0&&fPix>mPix,"receding artwork coverage "+style);
     Check(full.GetPixel(pane.Left+pane.Width/2,pane.Top+pane.Height/2).ToArgb()==TendStyle.Panel.ToArgb(),"countdown excluded "+style);
     Check(Equal(full,repeat),"deterministic artwork "+style);
     Check(!Equal(full,alternate),"palette changes paint "+style);
     Check(ArtPalette.Earth.Leaf==TendStyle.Sage,"approved fallback "+style);
    }
   }
   using(var vines=ArtBitmap("Vines",1000,null))using(var crystals=ArtBitmap("Crystals",1000,null))Check(!Equal(vines,crystals),"distinct artwork");
   // Wild Canopy visual progress uses the same session clock; intro is rapid but not replayed.
   long vc=0;var canopy=new TimerEngine(()=>vc,1,1);canopy.Start();
   Check(FocusArtwork.VisualLevel(canopy,"Vines",true)==0&&FocusArtwork.IsGrowing(canopy,"Vines",true),"intro starts clear");
   vc=750;Check(FocusArtwork.VisualLevel(canopy,"Vines",true)==500,"intro eased midpoint");
   canopy.Pause();vc+=5000;Check(FocusArtwork.VisualLevel(canopy,"Vines",true)==500&&!FocusArtwork.IsGrowing(canopy,"Vines",true),"intro pause frozen");
   canopy.Start();vc+=750;Check(FocusArtwork.VisualLevel(canopy,"Vines",true)==1000&&!FocusArtwork.IsGrowing(canopy,"Vines",true),"intro full without replay");
   vc+=29250;Check(FocusArtwork.VisualLevel(canopy,"Vines",true)==500,"proportional recession");
   canopy.Pause();vc+=100000;Check(FocusArtwork.VisualLevel(canopy,"Vines",true)==500,"paused recession");
   canopy.Start();vc+=29250;Check(canopy.Tick()&&FocusArtwork.VisualLevel(canopy,"Vines",true)==0,"zero clears");
   canopy.Select(Phase.Focus);canopy.Start();vc+=1000;Check(FocusArtwork.VisualLevel(canopy,"Vines",false)==0&&!FocusArtwork.IsGrowing(canopy,"Vines",false),"reduced motion suppresses intro");
   canopy.Reset();Check(FocusArtwork.VisualLevel(canopy,"Vines",true)==0,"reset clear");
   // Mineral Bloom visual progress uses the same session clock; intro is rapid but not replayed.
   long mc=0;var bloom=new TimerEngine(()=>mc,1,1);bloom.Start();
   Check(FocusArtwork.VisualLevel(bloom,"Crystals",true)==0&&FocusArtwork.IsGrowing(bloom,"Crystals",true),"intro starts clear");
   mc=750;Check(FocusArtwork.VisualLevel(bloom,"Crystals",true)==500,"intro eased midpoint");
   bloom.Pause();mc+=5000;Check(FocusArtwork.VisualLevel(bloom,"Crystals",true)==500&&!FocusArtwork.IsGrowing(bloom,"Crystals",true),"intro pause frozen");
   bloom.Start();mc+=750;Check(FocusArtwork.VisualLevel(bloom,"Crystals",true)==1000&&!FocusArtwork.IsGrowing(bloom,"Crystals",true),"intro full without replay");
   mc+=29250;Check(FocusArtwork.VisualLevel(bloom,"Crystals",true)==500,"proportional recession");
   bloom.Pause();mc+=100000;Check(FocusArtwork.VisualLevel(bloom,"Crystals",true)==500,"paused recession");
   bloom.Start();mc+=29250;Check(bloom.Tick()&&FocusArtwork.VisualLevel(bloom,"Crystals",true)==0,"zero clears");
   bloom.Select(Phase.Focus);bloom.Start();mc+=1000;Check(FocusArtwork.VisualLevel(bloom,"Crystals",false)==0&&!FocusArtwork.IsGrowing(bloom,"Crystals",false),"reduced motion suppresses intro");
   bloom.Reset();Check(FocusArtwork.VisualLevel(bloom,"Crystals",true)==0,"reset clear");
   Check(FocusArtwork.Normalize("Mineral Bloom")=="Crystals"&&FocusArtwork.DisplayStyle("Crystals")=="Mineral Bloom","Mineral Bloom legacy preference identity");
   Check(MineralBloom.OriginCount==17&&MineralBloom.CrystalCount==289,"Mineral Bloom bounded colonies");
   Check(FocusArtwork.Normalize("Wild Canopy")=="Vines"&&FocusArtwork.DisplayStyle("Vines")=="Wild Canopy","legacy preference identity");
   Check(WildCanopy.OriginCount==19,"all nineteen perimeter origins");
   foreach(string artStyle in new[]{"Vines","Crystals"})using(var full=ArtBitmap(artStyle,1000,null)){
    int top=0,bottom=0,left=0,right=0,protectedPixels=0;
    for(int y=0;y<full.Height;y++)for(int x=0;x<full.Width;x++)if(full.GetPixel(x,y).ToArgb()!=TendStyle.Panel.ToArgb()){
     if(y<12)top++;if(y>=full.Height-12)bottom++;if(x<12)left++;if(x>=full.Width-12)right++;
     if(Rectangle.Inflate(TendStyle.CountdownPane,-12,-12).Contains(x,y))protectedPixels++;
    }
    Check(top>0&&bottom>0&&left>0&&right>0,"coverage all four sides");
    Check(protectedPixels==0,"entire protected countdown interior clear");
   }
   // Exercise vector geometry and bounded texture cache at representative scale.
   foreach(string artStyle in new[]{"Vines","Crystals"})using(var large=new Bitmap(640,600))using(var g=Graphics.FromImage(large)){
    g.Clear(TendStyle.Panel);g.ScaleTransform(2,2);
    FocusArtwork.Paint(g,new Rectangle(Point.Empty,TendStyle.WidgetSize),TendStyle.CountdownPane,artStyle,1000,ArtPalette.Earth);
    Check(large.GetPixel(320,300).ToArgb()==TendStyle.Panel.ToArgb(),"scaled protected pane");
   }
   Console.WriteLine("Passed "+count+" timer/preferences/display/style checks.");return 0;
  }catch(Exception e){Console.Error.WriteLine(e);return 1;}finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
 }
}
