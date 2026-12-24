using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;

// Run from HW8 with Windows PowerShell: Add-Type -Path Tools/SkyboundArt.cs -ReferencedAssemblies System.Drawing; [SkyboundArt]::Draw()
public static class SkyboundArt {
    static Graphics g;
    static Bitmap bmp;
    static Random rng = new Random(81);
    static Color C(string hex) { return ColorTranslator.FromHtml("#"+hex); }
    static Brush B(string hex, int a=255) { return new SolidBrush(Color.FromArgb(a,C(hex))); }
    static Brush Fade(int y,int h,string a,string b) {
        return new LinearGradientBrush(new Rectangle(0,y,1,h),C(a),C(b),90f);
    }
    static void Begin(int w,int h) {
        bmp=new Bitmap(w,h);
        g=Graphics.FromImage(bmp);
        g.SmoothingMode=SmoothingMode.AntiAlias;
    }
    static void Save(string name) {
        string path="Assets/Skybound/Art/"+name+".png";
        if(!File.Exists(path)) bmp.Save(path,System.Drawing.Imaging.ImageFormat.Png);
        g.Dispose(); bmp.Dispose();
    }
    static void Oval(Brush b,int x,int y,int w,int h) {g.FillEllipse(b,x,y,w,h);}
    static void Poly(Brush b,params int[] p) {
        Point[] pts=new Point[p.Length/2];
        for(int i=0;i<pts.Length;i++) pts[i]=new Point(p[i*2],p[i*2+1]);
        g.FillPolygon(b,pts);
    }
    static void Star(int x,int y,int s,Brush b) {
        Poly(b,x,y-s,x+s/5,y-s/5,x+s*2/3,y,x+s/5,y+s/5,x,y+s,x-s/5,y+s/5,x-s*2/3,y,x-s/5,y-s/5);
    }
    static void Cat(int frame) {
        Begin(320,256);
        int d=new int[]{0,24,0,-24}[frame], lift=frame==2?10:0;
        Brush ink=B("0a102a"), gold=B("ffcf64"), blue=B("505790");
        var pen=new Pen(ink,23){StartCap=LineCap.Round,EndCap=LineCap.Round};
        g.DrawBezier(pen,114,170,14,185,79,58+d,22,78+d);
        Oval(blue,12,67+d,22,20);
        Star(20,72+d,13,gold);
        for(int i=0;i<4;i++){
            int x=i<2?120:207, step=i==0||i==3?d:-d;
            int y=232-(i%2==0?lift:0);
            pen.Color=C(i%2==0?"222949":"0a102a");
            g.DrawLine(pen,x,180,x+step,y);
            Oval(new SolidBrush(pen.Color),x+step-11,y-10,31,20);
        }
        g.TranslateTransform(0,lift/2);
        Oval(Fade(110,110,"384579","090f28"),80,119,159,95);
        Poly(ink,146,92,151,13,204,56,234,57,282,15,280,98);
        Poly(blue,155,31,162,76,188,56);
        Poly(blue,275,32,249,59,271,72);
        Oval(Fade(41,134,"2c3968","080e24"),139,47,151,123);
        Poly(ink,149,110,132,128,155,132,144,145,181,155,263,154,288,143,278,133,298,130,282,115);
        for(int i=0;i<2;i++){
            int x=181+68*i;
            Oval(gold,x,90,25,32);
            Oval(ink,x+12,92,7,27);
            Oval(Brushes.White,x+5,95,7,8);
        }
        Poly(B("b2c8ee"),224,123,234,123,229,128);
        Star(225,70,14,gold);
        g.DrawArc(new Pen(C("719ee6"),10),152,130,103,40,12,158);
        Star(214,176,21,gold);
        Save(frame==0?"cat_idle":"cat_walk"+frame);
    }
    public static void Draw() {
        for(int i=0;i<=3;i++) Cat(i);
        Begin(640,200);
        for(int j=0;j<3;j++){
            Brush b=Fade(0,200,"ffffff","697acd");
            int y=38-j*9;
            Oval(b,23,y,592,114);
            for(int i=0;i<8;i++) Oval(b,7+i*69,y+rng.Next(6,28),136,rng.Next(85,136));
        }
        Oval(B("edfaff"),39,22,562,52);
        Oval(Brushes.White,66,22,508,20);
        for(int i=0;i<5;i++) Star(113+102*i,104+(i%2)*22,13,B("fcfeff"));
        Save("cloud");
        Begin(256,384);
        g.FillRectangle(B("8b8bb3"),44,42,12,339);
        g.FillRectangle(B("ffdd8c"),44,42,6,339);
        Star(50,35,34,B("ffda81"));
        Poly(B("ffd177"),55,68,245,95,192,144,236,218,55,188);
        Poly(Fade(60,160,"5367cd","242262"),55,73,232,99,182,143,225,211,55,181);
        Star(118,136,48,B("ffe39c"));
        Save("flag");
        Begin(2400,1200);
        g.FillRectangle(Fade(0,1200,"0a1033","83ccfa"),0,0,2400,1200);
        for(int i=0;i<95;i++){
            g.DrawBezier(new Pen(Color.FromArgb(3,133,222,255),4),0,300+i*3,910,830,1540,-280+i*5,2400,63+i);
            g.DrawBezier(new Pen(Color.FromArgb(3,157,131,255),5),0,60+i,820,-50,1140,610+i*2,2400,300+i);
        }
        for(int i=0;i<1350;i++){
            int x=rng.Next(2400),y=rng.Next(1020),s=rng.Next(1,5);
            Oval(B("e6faff",rng.Next(50,216)),x,y,s,s);
            if(i%27==0) Star(x,y,rng.Next(6,17),B("ffedbd"));
        }
        for(int i=0;i<80;i++) Oval(B("cefaff",2),1510-i*2,148-i*2,180+4*i,180+4*i);
        var moon=new Region();
        var disk=new GraphicsPath(); disk.AddEllipse(1510,148,180,180);
        moon.Intersect(disk);
        disk.Reset(); disk.AddEllipse(1551,119,170,170);
        moon.Exclude(disk); g.FillRegion(B("fff3cf"),moon);
        Star(1630,218,26,B("ffefbd"));
        for(int j=0;j<3;j++){
            int y=895+j*130;
            for(int i=0;i<26;i++){
                int x=i*100,h=rng.Next(40,235);
                Poly(B("444493",50),x-200,y+120,x,y-h,x+180,y+120);
            }
            for(int i=0;i<70;i++){
                int x=rng.Next(-300,2400);
                Oval(B("d1e9ff",28),x,y+rng.Next(-65,55),rng.Next(200,550),rng.Next(55,145));
            }
        }
        Save("sky");
        Begin(1200,280);
        var fmt=new StringFormat(){Alignment=StringAlignment.Center};
        g.DrawString("S K Y B O U N D",new Font("Georgia",100,FontStyle.Bold,GraphicsUnit.Pixel),Brushes.White,600,8,fmt);
        g.DrawString("\u8e8d\u5411\u5929\u969b    \u2726    \u904e\u95dc\u6210\u529f",new Font("Microsoft JhengHei",50,FontStyle.Bold,GraphicsUnit.Pixel),B("ffe2a2"),600,160,fmt);
        Save("clear_title");
        Begin(800,100);
        g.DrawString("\u9ede\u64ca\u756b\u9762\u518d\u73a9\u4e00\u6b21",new Font("Microsoft JhengHei",44,FontStyle.Bold,GraphicsUnit.Pixel),Brushes.White,400,12,fmt);
        Save("replay");
    }
}
