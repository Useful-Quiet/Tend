using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// The animation palette supplies semantic paint roles independently of the original geometry.
// Only the verified Tend earth-tone family is exposed; unknown/missing tokens use that family.
sealed class ArtPalette {
    internal readonly Color Ground,Stem,Leaf,Highlight,Facet,Shadow;
    internal ArtPalette(Color ground,Color stem,Color leaf,Color highlight,Color facet,Color shadow) {
        Ground=Opaque(ground,TendStyle.Panel);Stem=Opaque(stem,TendStyle.Mix(TendStyle.Panel,TendStyle.Sage,.48));
        Leaf=Opaque(leaf,TendStyle.Sage);Highlight=Opaque(highlight,TendStyle.Ochre);
        Facet=Opaque(facet,TendStyle.Mix(TendStyle.Panel,TendStyle.Sage,.75));Shadow=Opaque(shadow,TendStyle.Dark);
    }
    static Color Opaque(Color value,Color fallback){return value.IsEmpty||value.A!=255?fallback:value;}
    internal static ArtPalette Earth {get{return new ArtPalette(Color.Empty,Color.Empty,Color.Empty,Color.Empty,Color.Empty,Color.Empty);}}
}
static class FocusArtwork {
    internal static readonly string[] Styles={"Off","Wild Canopy","Crystals"};
    internal const int Steps=1000;
    [DllImport("user32.dll",SetLastError=true)] static extern bool SystemParametersInfo(uint action,uint param,[MarshalAs(UnmanagedType.Bool)] out bool enabled,uint flags);
    internal static bool MotionAllowed(){
        if(SystemInformation.HighContrast)return false;
        try {bool enabled;return SystemParametersInfo(0x1042,0,out enabled,0)&&enabled;}catch{return false;}
    }
    internal static string Normalize(string style){return style=="Wild Canopy"?"Vines":style=="Vines"||style=="Crystals"?style:"Off";}
    internal static int Level(TimerEngine timer,string style,bool motion){return !motion||Normalize(style)=="Off"?0:(int)Math.Ceiling(timer.FocusRemainingFraction*Steps);}
    internal const long GrowthMillis=1500;
    internal static string DisplayStyle(string style){return Normalize(style)=="Vines"?"Wild Canopy":Normalize(style);}
    internal static bool IsGrowing(TimerEngine timer,string style,bool motion){
        return motion&&Normalize(style)=="Vines"&&timer.Phase==Phase.Focus&&timer.State==TimerState.Running&&timer.FocusElapsedMillis<GrowthMillis;
    }
    internal static int VisualLevel(TimerEngine timer,string style,bool motion){
        int level=Level(timer,style,motion);
        if(level==0||Normalize(style)!="Vines")return level;
        long elapsed=timer.FocusElapsedMillis,total=timer.FocusDurationMillis;
        if(elapsed<GrowthMillis){
            double t=elapsed/(double)GrowthMillis;
            return (int)Math.Round(Steps*t*t*(3-2*t));
        }
        return (int)Math.Ceiling(Steps*Math.Max(0,Math.Min(1,(total-elapsed)/(double)Math.Max(1,total-GrowthMillis))));
    }
    internal static void Paint(Graphics g,Rectangle canvas,Rectangle protectedPane,string style,int level,ArtPalette colors){
        if(level<=0||Normalize(style)=="Off"||canvas.Width<=0||canvas.Height<=0)return;
        colors=colors??ArtPalette.Earth;
        var saved=g.Save();
        try{
            g.SetClip(canvas,CombineMode.Intersect);
            using(var exclusion=TendStyle.Rounded(protectedPane,12))using(var region=new Region(exclusion))g.ExcludeClip(region);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            double amount=Math.Min(Steps,level)/(double)Steps;
            if(Normalize(style)=="Vines"){WildCanopy.Paint(g,canvas,amount,colors);return;}
            // Preserve the existing crystal renderer unchanged pending approved crystal visual refinement.
            int reach=(int)Math.Ceiling(Math.Min(canvas.Width,canvas.Height)*.5*amount);
            using(var wash=new SolidBrush(TendStyle.Mix(colors.Ground,colors.Stem,.46))){
                g.FillRectangle(wash,canvas.Left,canvas.Top,canvas.Width,reach);
                g.FillRectangle(wash,canvas.Left,canvas.Bottom-reach,canvas.Width,reach);
                g.FillRectangle(wash,canvas.Left,canvas.Top,reach,canvas.Height);
                g.FillRectangle(wash,canvas.Right-reach,canvas.Top,reach,canvas.Height);
            }
            var rng=new Random(42731);
            // Each sprig/shard recedes toward its nearest edge rather than changing randomly each frame.
            for(int y=-12;y<canvas.Height+24;y+=30)for(int x=-12;x<canvas.Width+24;x+=28){
                float cx=x+rng.Next(-8,9),cy=y+rng.Next(-8,9);
                double edge=Math.Max(0,Math.Min(Math.Min(cx,canvas.Width-cx),Math.Min(cy,canvas.Height-cy)));
                double threshold=Math.Min(.92,edge/(Math.Min(canvas.Width,canvas.Height)*.5));
                float scale=(float)Math.Max(0,Math.Min(1,(amount-threshold)/.22));
                int angle=rng.Next(-45,46),variant=rng.Next(0,3);
                float length=rng.Next(25,49);
                if(scale<=0)continue;
                var item=g.Save();
                try{
                    g.TranslateTransform(canvas.Left+cx,canvas.Top+cy);
                    if(cx<canvas.Width/2)angle=-angle;
                    if(cy>canvas.Height/2)angle+=180;
                    g.RotateTransform(angle);g.ScaleTransform(scale,scale);
                    Crystal(g,length,variant,colors);
                }finally{g.Restore(item);}
            }
        }finally{g.Restore(saved);}
    }
    static void Crystal(Graphics g,float length,int variant,ArtPalette c){
        float w=7+variant*2,h=length*.54f;
        var pts=new[]{new PointF(-w,h),new PointF(-w,-h*.48f),new PointF(0,-h),new PointF(w,-h*.45f),new PointF(w,h)};
        using(var b=new SolidBrush(c.Facet))g.FillPolygon(b,pts);
        using(var b=new SolidBrush(c.Leaf))g.FillPolygon(b,new[]{pts[1],pts[2],new PointF(1,-h*.25f),new PointF(1,h),pts[0]});
        using(var b=new SolidBrush(c.Shadow))g.FillPolygon(b,new[]{pts[2],pts[3],pts[4],new PointF(1,h),new PointF(1,-h*.25f)});
        using(var b=new SolidBrush(c.Highlight))g.FillPolygon(b,new[]{pts[1],pts[2],new PointF(1,-h*.25f)});
        using(var outline=new Pen(c.Stem,1))g.DrawPolygon(outline,pts);
        using(var b=new SolidBrush(c.Facet))g.FillPolygon(b,new[]{new PointF(w*.5f,h),new PointF(w*1.5f,-h*.22f),new PointF(w*2.1f,-h*.45f),new PointF(w*2.4f,h*.15f),new PointF(w*1.5f,h)});
    }
}
