using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

// Native port of the owner-approved Wild Canopy visual study.
// Geometry is generated once from stable perimeter origins; paint roles and
// procedural leaf sprites are separate. Logical coordinates are 320 x 300.
static class WildCanopy {
    const float W=320,H=300;
    static readonly float[][] Origins={
        new float[]{27,-9,15,39,85,56,139,91},new float[]{142,-8,159,40,84,31,53,94},
        new float[]{250,-8,280,39,249,81,192,90},new float[]{329,20,279,5,307,58,302,112},
        new float[]{330,114,292,98,325,150,296,204},new float[]{330,242,287,221,235,261,172,212},
        new float[]{310,309,307,255,245,272,189,220},new float[]{210,310,237,271,170,261,97,252},
        new float[]{82,310,102,274,46,250,20,207},new float[]{-8,282,38,250,0,191,24,147},
        new float[]{-8,158,35,141,5,110,81,92},new float[]{-8,41,37,19,43,81,119,92},
        new float[]{10,-9,6,41,65,19,102,68},new float[]{320,-10,288,42,300,71,231,84},
        new float[]{330,296,264,245,218,281,153,247},new float[]{-10,310,39,280,41,245,97,219},
        new float[]{86,-8,54,29,127,23,178,89},new float[]{-9,90,26,68,49,108,99,91},
        new float[]{330,181,311,228,241,215,186,247}
    };
    sealed class Rng {
        uint seed;
        internal Rng(uint seed){this.seed=seed;}
        internal double Next(){seed=unchecked(seed*1664525u+1013904223u);return seed/4294967296.0;}
    }
    struct Sample {internal PointF P;internal float Angle;}
    sealed class Curve {
        internal readonly PointF[] Points=new PointF[73];
        readonly double[] distance=new double[73];
        internal double Length {get{return distance[72];}}
        internal Curve(PointF[] p){
            for(int i=0;i<=72;i++){
                double t=i/72.0,u=1-t;
                Points[i]=new PointF((float)(u*u*u*p[0].X+3*u*u*t*p[1].X+3*u*t*t*p[2].X+t*t*t*p[3].X),(float)(u*u*u*p[0].Y+3*u*u*t*p[1].Y+3*u*t*t*p[2].Y+t*t*t*p[3].Y));
                if(i>0){double dx=Points[i].X-Points[i-1].X,dy=Points[i].Y-Points[i-1].Y;distance[i]=distance[i-1]+Math.Sqrt(dx*dx+dy*dy);}
            }
        }
        internal Sample At(double f){
            double target=Clamp(f)*Length;int i=1;
            while(i<72&&distance[i]<target)i++;
            PointF a=Points[i-1],b=Points[i];double n=(target-distance[i-1])/Math.Max(.001,distance[i]-distance[i-1]);
            return new Sample{P=new PointF((float)(a.X+(b.X-a.X)*n),(float)(a.Y+(b.Y-a.Y)*n)),Angle=(float)Math.Atan2(b.Y-a.Y,b.X-a.X)};
        }
        internal PointF[] Prefix(double growth){
            if(growth>=1)return Points;
            double end=Length*growth;int count=1;
            while(count<73&&distance[count]<end)count++;
            var points=new PointF[count+1];Array.Copy(Points,points,count);points[count]=At(growth).P;return points;
        }
    }
    sealed class Leaf {internal double F,Size,Tilt,Bend;internal int Color,Shape,Tip,Side;internal Sample Anchor;}
    sealed class Branch {internal double F;internal Vine Child;}
    sealed class Vine {
        internal Curve Curve;
        internal List<Leaf> Leaves=new List<Leaf>();
        internal List<Branch> Branches=new List<Branch>();
        internal double Delay,Rate;
    }
    static readonly Vine[] Vines=MakeGeometry();
    static Vine[] MakeGeometry(){
        var rng=new Rng(3167);var vines=new Vine[Origins.Length];
        for(int i=0;i<vines.Length;i++){
            var p=new PointF[4];for(int j=0;j<4;j++)p[j]=new PointF(Origins[i][j*2]+(float)(j==0?0:(rng.Next()-.5)*11),Origins[i][j*2+1]+(float)(j==0?0:(rng.Next()-.5)*11));
            vines[i]=MakeVine(p,rng,0);
        }return vines;
    }
    static Vine MakeVine(PointF[] p,Rng rng,int depth){
        var v=new Vine{Curve=new Curve(p)};
        for(double d=v.Curve.Length*(depth>0 ? .27 : .15);d<v.Curve.Length-3;d+=12*(.78+rng.Next()*.52)){
            double f=d/v.Curve.Length;int side=v.Leaves.Count%2==0?-1:1;
            var leaf=new Leaf{F=f,Side=side,Size=15.2*(.64+rng.Next()*.7)*(depth>0 ? .77 : 1),Tilt=side*(.65+rng.Next()*.8),Color=(int)(rng.Next()*5),Bend=(rng.Next()-.5)*.3,Anchor=v.Curve.At(f)};
            // A small procedural atlas preserves natural variation without a texture per leaf.
            leaf.Shape=(int)Math.Round((Math.Sin(f*51+leaf.Color*2.37)+1)*2);
            leaf.Tip=(int)Math.Round((Math.Sin(f*81)+1));
            v.Leaves.Add(leaf);
        }
        if(depth==0)for(int j=0;j<3;j++){
            double f=.29+j*.22+rng.Next()*.07;var a=v.Curve.At(f);int side=j%2==0?1:-1;
            double angle=a.Angle+side*(.7+rng.Next()*.65),len=49*(.8+rng.Next()*.4);
            double dx=Math.Cos(angle),dy=Math.Sin(angle),nx=-dy,ny=dx;var q=a.P;
            var points=new[]{q,new PointF(q.X+(float)(dx*len*.24+nx*side*7),q.Y+(float)(dy*len*.24+ny*side*7)),new PointF(q.X+(float)(dx*len*.74+nx*side*10),q.Y+(float)(dy*len*.74+ny*side*10)),new PointF(q.X+(float)(dx*len),q.Y+(float)(dy*len))};
            v.Branches.Add(new Branch{F=f,Child=MakeVine(points,rng,1)});
        }
        v.Delay=rng.Next()*.12;v.Rate=.83+rng.Next()*.35;
        return v;
    }
    static double Clamp(double n){return Math.Max(0,Math.Min(1,n));}
    static double Smooth(double n){n=Clamp(n);return n*n*(3-2*n);}
    // Sprite cache is bounded to 5 x 5 x 3 variations for the active palette (under 4 MB).
    // Each sprite is generated from original vector geometry at high resolution and drawn at its actual scale.
    static readonly Bitmap[,,] Sprites=new Bitmap[5,5,3];
    static ArtPalette cachedColors;
    static readonly object cacheLock=new object();
    static bool SamePalette(ArtPalette a,ArtPalette b){
        return a!=null&&b!=null&&a.Ground==b.Ground&&a.Stem==b.Stem&&a.Leaf==b.Leaf&&a.Highlight==b.Highlight&&a.Facet==b.Facet&&a.Shadow==b.Shadow;
    }
    static void EnsurePalette(ArtPalette c){
        if(SamePalette(c,cachedColors))return;
        for(int i=0;i<5;i++)for(int j=0;j<5;j++)for(int k=0;k<3;k++){
            if(Sprites[i,j,k]!=null){Sprites[i,j,k].Dispose();Sprites[i,j,k]=null;}
        }
        cachedColors=c;
    }
    static Color LeafColor(ArtPalette c,int i){
        switch(i){case 0:return c.Leaf;case 1:return TendStyle.Mix(c.Leaf,c.Stem,.25);case 2:return TendStyle.Mix(c.Leaf,c.Stem,.48);case 3:return TendStyle.Mix(c.Leaf,TendStyle.Ink,.18);default:return TendStyle.Mix(c.Leaf,c.Highlight,.18);}
    }
    static Bitmap Sprite(Leaf leaf,ArtPalette c){
        int i=leaf.Color,j=leaf.Shape,k=leaf.Tip;
        if(Sprites[i,j,k]!=null)return Sprites[i,j,k];
        var b=new Bitmap(128,88,PixelFormat.Format32bppPArgb);
        using(var g=Graphics.FromImage(b)){
            g.Clear(Color.Transparent);g.SmoothingMode=SmoothingMode.AntiAlias;g.ScaleTransform(60,60);g.TranslateTransform(.10f,.73f);
            float variation=(j-2)/2f,width=.85f+variation*.12f,upper=.43f*width,lower=.40f*(1+variation*.13f),tip=1.49f+(k-1)*.11f;
            float bend=variation*.055f,stalk=.23f;
            var baseColor=LeafColor(c,i);
            using(var petiole=new Pen(TendStyle.Mix(c.Stem,c.Leaf,.28),.055f)){petiole.StartCap=petiole.EndCap=LineCap.Round;g.DrawBezier(petiole,0,0,.10f,-.085f,.17f,-.06f,stalk,0);}
            g.TranslateTransform(stalk,0);
            using(var shape=new GraphicsPath()){
                shape.AddBezier(.055f,0,.22f,-upper*.85f,.57f,-upper*1.10f,.91f,-upper*.71f);
                shape.AddBezier(.91f,-upper*.71f,1.16f,-upper*.37f,1.30f,-upper*.19f,tip,bend);
                shape.AddBezier(tip,bend,1.08f,lower*.37f,.83f,lower*.98f,.46f,lower);
                shape.AddBezier(.46f,lower,.23f,lower*.8f,.12f,lower*.35f,.055f,0);shape.CloseFigure();
                using(var fill=new LinearGradientBrush(new PointF(.2f,-upper),new PointF(.85f,lower),baseColor,TendStyle.Mix(baseColor,c.Shadow,.34))){
                    var blend=new ColorBlend();blend.Colors=new[]{TendStyle.Mix(baseColor,TendStyle.Ink,.13),baseColor,TendStyle.Mix(baseColor,c.Shadow,.34)};blend.Positions=new[]{0f,.46f,1f};fill.InterpolationColors=blend;g.FillPath(fill,shape);
                }
                using(var outline=new Pen(TendStyle.Mix(baseColor,c.Shadow,.57),.023f))g.DrawPath(outline,shape);
                var clipped=g.Save();g.SetClip(shape,CombineMode.Intersect);
                using(var fold=new GraphicsPath()){
                    fold.AddBezier(.055f,0,.48f,.025f,.91f,bend*.25f,tip,bend);
                    fold.AddLine(tip,bend,tip+.1f,lower+.15f);fold.AddLine(tip+.1f,lower+.15f,0,lower+.15f);fold.CloseFigure();
                    using(var shadow=new SolidBrush(Color.FromArgb(45,c.Shadow)))g.FillPath(shadow,fold);
                }
                var vein=TendStyle.Mix(baseColor,TendStyle.Ink,.65);
                using(var mid=new Pen(Color.FromArgb(190,vein),.035f))g.DrawBezier(mid,.035f,0,.42f,.03f,.97f,bend*.35f,tip*.96f,bend);
                using(var secondary=new Pen(Color.FromArgb(120,vein),.013f))using(var tertiary=new Pen(Color.FromArgb(56,vein),.009f)){
                    for(int n=1;n<=7;n++){
                        float x=.05f+n*tip/9,t=x/tip,y=bend*t*t,reach=(float)Math.Sin(Math.PI*t)*.88f,endX=x+.16f+(1-t)*.12f,yu=-upper*reach,yl=lower*reach;
                        g.DrawBezier(secondary,x,y,x+.06f,yu*.3f,x+.11f,yu*.6f,endX,yu);
                        g.DrawBezier(secondary,x+.025f,y,x+.10f,yl*.31f,x+.16f,yl*.65f,endX+.023f,yl);
                        if(n<7){g.DrawLine(tertiary,x+.07f,yu*.42f,x+.22f,yu*.58f);g.DrawLine(tertiary,x+.09f,yl*.42f,x+.23f,yl*.61f);}
                    }
                }
                g.Restore(clipped);
            }
        }
        Sprites[i,j,k]=b;return b;
    }
    static void DrawVine(Graphics g,Vine v,double amount,ArtPalette c,Pen shadow,Pen stem,Pen branchShadow,Pen branchStem,int depth){
        double growth=depth>0?Clamp(amount):Math.Pow(Clamp((amount-v.Delay)/(1-v.Delay)),v.Rate);
        if(growth<=0)return;
        var points=v.Curve.Prefix(growth);g.DrawLines(depth>0?branchShadow:shadow,points);g.DrawLines(depth>0?branchStem:stem,points);
        foreach(var branch in v.Branches)if(growth>branch.F)DrawVine(g,branch.Child,Clamp((growth-branch.F)/(.75-branch.F*.3)),c,shadow,stem,branchShadow,branchStem,1);
        foreach(var leaf in v.Leaves)if(growth>leaf.F){
            float size=(float)(leaf.Size*Smooth((growth-leaf.F)/.12));if(size<.035f)continue;
            var state=g.Save();
            try{
                g.TranslateTransform(leaf.Anchor.P.X,leaf.Anchor.P.Y);g.RotateTransform((float)((leaf.Anchor.Angle+leaf.Tilt+leaf.Bend)*180/Math.PI));
                g.ScaleTransform(size,size);
                g.DrawImage(Sprite(leaf,c),new RectangleF(-.10f,-.73f,128f/60,88f/60));
            }finally{g.Restore(state);}
        }
    }
    static Pen StemPen(Color c,float width){return new Pen(c,width){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round};}
    internal static int OriginCount{get{return Vines.Length;}}
    internal static void Paint(Graphics g,Rectangle canvas,double amount,ArtPalette c){
        if(amount<=0)return;
        lock(cacheLock){
            EnsurePalette(c);var state=g.Save();
            try{
                g.TranslateTransform(canvas.Left,canvas.Top);g.ScaleTransform(canvas.Width/W,canvas.Height/H);
                g.InterpolationMode=InterpolationMode.HighQualityBilinear;
                using(var shadow=StemPen(TendStyle.Mix(c.Stem,c.Shadow,.6),2.4f))
                using(var stem=StemPen(TendStyle.Mix(c.Stem,c.Leaf,.48),1.65f))
                using(var branchShadow=StemPen(TendStyle.Mix(c.Stem,c.Shadow,.6),1.71f))
                using(var branchStem=StemPen(TendStyle.Mix(c.Stem,c.Leaf,.48),.91f)){
                    foreach(var v in Vines)DrawVine(g,v,amount,c,shadow,stem,branchShadow,branchStem,0);
                }
            }finally{g.Restore(state);}
        }
    }
}
