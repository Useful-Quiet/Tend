using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

// Deterministic, original Mineral Bloom study. Geometry is generated once in
// 320x300 design coordinates; only growth and resolution-independent placement change.
static class MineralBloom {
    sealed class RandomSequence {
        uint seed=9708;
        internal double Next(){seed=unchecked(seed*1664525u+1013904223u);return seed/4294967296.0;}
    }
    sealed class Crystal {
        internal double X,Y,Angle,Length,Width,Delay,Tip,Skew,Detail,Rate;
        internal int ColorIndex;
        internal Bitmap Sprite;
        internal float PadX,PadY;
        internal double FinalWidth {
            get {
                double v=Math.Sin(X*12.9898+Y*78.233+Detail*10)*43758.5453;
                v-=Math.Floor(v);
                double w=Lerp(Width,Length/Lerp(2.8,9,Math.Pow(v,1.18)),.80);
                return Clamp(w*(v<.29?1.16:v>.82?.77:1),2.5,43);
            }
        }
    }
    sealed class Branch {
        internal double Fraction;
        internal Crystal Main;
        internal readonly List<Crystal> Satellites=new List<Crystal>();
    }
    sealed class Colony {
        internal Crystal Main;
        internal readonly List<Crystal> Spurs=new List<Crystal>();
        internal readonly List<Branch> Branches=new List<Branch>();
    }
    static readonly List<Crystal> All=new List<Crystal>();
    static readonly List<Colony> Colonies=Create();
    static readonly object Gate=new object();
    static int[] paletteKey;
    internal static int OriginCount {get{return Colonies.Count;}}
    internal static int CrystalCount {get{return All.Count;}}
    static double Clamp(double x,double a,double b){return Math.Max(a,Math.Min(b,x));}
    static double Lerp(double a,double b,double t){return a+(b-a)*t;}
    static double Ease(double x){x=Clamp(x,0,1);return x*x*(3-2*x);}
    static Crystal Make(RandomSequence r,double x,double y,double angle,double length,double width,double delay=0){
        var c=new Crystal{X=x,Y=y,Angle=angle,Length=length,Width=width,Delay=delay,ColorIndex=(int)(r.Next()*5),Tip=.67+r.Next()*.15,Skew=(r.Next()-.5)*.38,Detail=r.Next(),Rate=.88+r.Next()*.24};
        All.Add(c);return c;
    }
    static List<Colony> Create(){
        int[,] routes={{24,-6,140,92},{101,-7,218,83},{196,-6,83,87},{273,-6,176,92},{323,24,190,91},{323,73,235,91},{324,139,283,241},{324,208,176,237},{324,269,156,247},{310,306,179,215},{236,306,101,236},{167,305,264,211},{79,305,206,249},{15,303,128,215},{-5,257,143,219},{-5,195,53,243},{-5,126,94,84},{-5,54,155,91},{4,-5,109,74}};
        int[] ids={0,1,2,3,4,5,6,7,8,9,10,12,13,14,16,17,18};
        var r=new RandomSequence();var result=new List<Colony>();
        foreach(int id in ids){
            double x=routes[id,0],y=routes[id,1],dx=routes[id,2]-x,dy=routes[id,3]-y;
            double a=Math.Atan2(dy,dx)+(r.Next()-.5)*.12,l=Math.Sqrt(dx*dx+dy*dy)*1.06,w=Lerp(7,13,r.Next());
            var colony=new Colony{Main=Make(r,x,y,a,l,w,r.Next()*.07)};
            for(int j=0;j<4;j++){
                int side=j%2==0?-1:1;double offset=(j+1)*3.4*side;
                colony.Spurs.Add(Make(r,x-Math.Sin(a)*offset,y+Math.Cos(a)*offset,a+side*(.27+r.Next()*.63),l*(.34+r.Next()*.36),w*(.60+r.Next()*.62),r.Next()*.16));
            }
            for(int j=0;j<4;j++){
                double f=.19+j*(.58/3)+(r.Next()-.5)*.045;int side=j%2==0?-1:1;
                double px=x+Math.Cos(a)*l*f,py=y+Math.Sin(a)*l*f,ba=a+side*(.44+r.Next()*.68);
                var branch=new Branch{Fraction=f,Main=Make(r,px,py,ba,42*(1+r.Next()*.54),w*(.55+r.Next()*.55))};
                for(int k=0;k<2;k++){
                    double sf=.12+k*.20;var b=branch.Main;
                    branch.Satellites.Add(Make(r,px+Math.Cos(ba)*b.Length*sf,py+Math.Sin(ba)*b.Length*sf,ba+(k%2==0?-1:1)*(.50+r.Next()*.55),b.Length*(.31+r.Next()*.32),b.Width*(.45+r.Next()*.48)));
                }
                colony.Branches.Add(branch);
            }
            result.Add(colony);
        }
        return result;
    }
    static double Growth(Crystal c,double a){return Math.Pow(Clamp((a-c.Delay)/(1-c.Delay),0,1),c.Rate);}
    static Color Mix(Color a,Color b,double t){return TendStyle.Mix(a,b,t);}
    static PointF P(double x,double y){return new PointF((float)x,(float)y);}
    static void Face(Graphics g,Color c,params PointF[] p){using(var b=new SolidBrush(c))g.FillPolygon(b,p);}
    static void Line(Graphics g,Color c,float w,params PointF[] p){using(var pen=new Pen(c,w))g.DrawLines(pen,p);}
    static void Cache(Crystal c,ArtPalette palette,Color[] tones){
        double l=c.Length,w=c.FinalWidth;
        c.PadX=(float)(w*.3+2);c.PadY=(float)(w*.75+2);
        var bmp=new Bitmap((int)Math.Ceiling((l+2*c.PadX)*2),(int)Math.Ceiling(2*c.PadY*2),PixelFormat.Format32bppPArgb);
        try{
            using(var g=Graphics.FromImage(bmp)){
                g.SmoothingMode=SmoothingMode.AntiAlias;g.ScaleTransform(2,2);g.TranslateTransform(c.PadX,c.PadY);
                double shoulder=l*Clamp(c.Tip-w/l*.12,.55,.82),ridge=-w*(.10+c.Skew*.18);
                PointF b0=P(0,-w*.61),b1=P(w*.19,ridge),b2=P(0,w*.64),b3=P(-w*.23,w*.10);
                PointF s0=P(shoulder-w*.19,-w*.61),s1=P(shoulder+w*.10,ridge),s2=P(shoulder-w*.12,w*.64),s3=P(shoulder-w*.34,w*.10),top=P(l,w*c.Skew);
                int stable=((int)(c.Detail*1007)+c.ColorIndex*31)%10;
                Color baseColor=tones[stable],secondary=tones[(c.ColorIndex+(int)(c.Detail*7)+3)%10],ground=palette.Ground;
                Color zoned=Mix(baseColor,secondary,.22),dark=Mix(zoned,ground,.57),mid=Mix(zoned,ground,.23),bright=Mix(baseColor,TendStyle.Ink,.22+c.Detail*.18),pale=Mix(baseColor,TendStyle.Ink,.57),seam=Mix(baseColor,ground,.44);
                Face(g,dark,b0,b3,s3,s0);Face(g,bright,b0,b1,s1,s0);Face(g,mid,b1,b2,s2,s1);Face(g,dark,b2,b3,s3,s2);
                Face(g,pale,s0,s1,top);Face(g,Mix(bright,zoned,.26),s1,s2,top);Face(g,Mix(mid,ground,.2),s2,s3,top);Face(g,Mix(baseColor,ground,.36),s3,s0,top);
                double z=.40+c.Detail*.18;
                Line(g,Mix(mid,secondary,.35),.55f,P(Lerp(b0.X,s0.X,z),Lerp(b0.Y,s0.Y,z)),P(Lerp(b1.X,s1.X,z),Lerp(b1.Y,s1.Y,z)),P(Lerp(b2.X,s2.X,z),Lerp(b2.Y,s2.Y,z)));
                Line(g,seam,.55f,b0,s0,top,s2,b2,b3,b0);Line(g,Mix(bright,pale,.35),.5f,b1,s1,top);
            }
            c.Sprite=bmp;
        }catch{bmp.Dispose();throw;}
    }
    static void Draw(Graphics g,Crystal c,double a,ArtPalette palette,Color[] tones){
        if(a<=.002)return;
        if(c.Sprite==null)Cache(c,palette,tones);
        double w=Math.Min(c.Length*a*.85,c.FinalWidth*Math.Pow(a,.86));
        var state=g.Save();
        try{
            g.TranslateTransform((float)c.X,(float)c.Y);g.RotateTransform((float)(c.Angle*180/Math.PI));
            g.ScaleTransform((float)a,(float)(w/c.FinalWidth));
            g.DrawImage(c.Sprite,new RectangleF(-c.PadX,-c.PadY,c.Sprite.Width/2f,c.Sprite.Height/2f));
        }finally{g.Restore(state);}
    }
    internal static void Paint(Graphics g,Rectangle canvas,double amount,ArtPalette palette){
        if(amount<=0)return;
        lock(Gate){
            Color[] tones={palette.Leaf,palette.Highlight,palette.Rust,palette.Sand,palette.Leaf,palette.Rust,palette.Highlight,palette.Sand,Mix(palette.Ground,palette.Leaf,.27),palette.Leaf};
            int[] key={palette.Ground.ToArgb(),palette.Leaf.ToArgb(),palette.Highlight.ToArgb(),palette.Rust.ToArgb(),palette.Sand.ToArgb()};
            bool same=paletteKey!=null;
            for(int i=0;same&&i<key.Length;i++)same=key[i]==paletteKey[i];
            if(!same){
                foreach(var c in All){if(c.Sprite!=null){c.Sprite.Dispose();c.Sprite=null;}}
                paletteKey=key;
            }
            var state=g.Save();
            try{
                g.TranslateTransform(canvas.Left,canvas.Top);g.ScaleTransform(canvas.Width/320f,canvas.Height/300f);
                g.InterpolationMode=InterpolationMode.HighQualityBilinear;
                foreach(var colony in Colonies){
                    double a=Growth(colony.Main,amount);Draw(g,colony.Main,a,palette,tones);
                    foreach(var b in colony.Branches){
                        double ba=Ease((a-b.Fraction)/(1-b.Fraction));Draw(g,b.Main,ba,palette,tones);
                        for(int k=0;k<b.Satellites.Count;k++){double sf=.12+k*.20;Draw(g,b.Satellites[k],Ease((ba-sf)/(1-sf)),palette,tones);}
                    }
                    foreach(var spur in colony.Spurs)Draw(g,spur,Growth(spur,amount),palette,tones);
                }
            }finally{g.Restore(state);}
        }
    }
}
