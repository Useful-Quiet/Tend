using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// The animation palette supplies semantic paint roles independently of the original geometry.
// Only the verified Tend earth-tone family is exposed; unknown/missing tokens use that family.
sealed class ArtPalette {
    internal readonly Color Ground,Stem,Leaf,Highlight,Facet,Shadow,Rust,Sand;
    internal ArtPalette(Color ground,Color stem,Color leaf,Color highlight,Color facet,Color shadow,Color rust=default(Color),Color sand=default(Color)) {
        Ground=Opaque(ground,TendStyle.Panel);Stem=Opaque(stem,TendStyle.Mix(TendStyle.Panel,TendStyle.Sage,.48));
        Leaf=Opaque(leaf,TendStyle.Sage);Highlight=Opaque(highlight,TendStyle.Ochre);
        Facet=Opaque(facet,TendStyle.Mix(TendStyle.Panel,TendStyle.Sage,.75));Shadow=Opaque(shadow,TendStyle.Dark);
        Rust=Opaque(rust,TendStyle.Mix(Highlight,Shadow,.32));Sand=Opaque(sand,TendStyle.Mix(Highlight,Ground,.28));
    }
    static Color Opaque(Color value,Color fallback){return value.IsEmpty||value.A!=255?fallback:value;}
    internal static ArtPalette Earth {get{return new ArtPalette(Color.Empty,Color.Empty,Color.Empty,Color.Empty,Color.Empty,Color.Empty,Color.FromArgb(183,123,96),Color.FromArgb(162,132,94));}}
}
static class FocusArtwork {
    internal static readonly string[] Styles={"Off","Wild Canopy","Mineral Bloom"};
    internal const int Steps=1000;
    [DllImport("user32.dll",SetLastError=true)] static extern bool SystemParametersInfo(uint action,uint param,[MarshalAs(UnmanagedType.Bool)] out bool enabled,uint flags);
    internal static bool MotionAllowed(){
        if(SystemInformation.HighContrast)return false;
        try {bool enabled;return SystemParametersInfo(0x1042,0,out enabled,0)&&enabled;}catch{return false;}
    }
    internal static string Normalize(string style){return style=="Wild Canopy"?"Vines":style=="Mineral Bloom"?"Crystals":style=="Vines"||style=="Crystals"?style:"Off";}
    internal static int Level(TimerEngine timer,string style,bool motion){return !motion||Normalize(style)=="Off"?0:(int)Math.Ceiling(timer.FocusRemainingFraction*Steps);}
    internal const long GrowthMillis=1500;
    internal static string DisplayStyle(string style){return Normalize(style)=="Vines"?"Wild Canopy":Normalize(style)=="Crystals"?"Mineral Bloom":"Off";}
    internal static bool IsGrowing(TimerEngine timer,string style,bool motion){
        return motion&&Normalize(style)!="Off"&&timer.Phase==Phase.Focus&&timer.State==TimerState.Running&&timer.FocusElapsedMillis<GrowthMillis;
    }
    internal static int VisualLevel(TimerEngine timer,string style,bool motion){
        int level=Level(timer,style,motion);
        if(level==0)return level;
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
            MineralBloom.Paint(g,canvas,amount,colors);
        }finally{g.Restore(saved);}
    }
}
