using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;

// Windows PowerShell: Add-Type -Path Tools/SkyboundSigns.cs -ReferencedAssemblies System.Drawing; [SkyboundSigns]::Draw()
public static class SkyboundSigns
{
    static void Panel(Graphics g, Brush brush, Pen border, int x, int y, int w, int h, int r)
    {
        using (var path = new GraphicsPath())
        {
            path.AddArc(x,y,r,r,180,90);
            path.AddArc(x+w-r,y,r,r,270,90);
            path.AddArc(x+w-r,y+h-r,r,r,0,90);
            path.AddArc(x,y+h-r,r,r,90,90);
            path.CloseFigure();
            g.FillPath(brush,path);
            g.DrawPath(border,path);
        }
    }

    public static void Draw()
    {
        string dir="Assets/Skybound/Art/";
        using(var font=new Font("Microsoft JhengHei",50,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var key=new Font("Segoe UI",38,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var center=new StringFormat(){Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
        using(var navy=new SolidBrush(Color.FromArgb(233,15,27,63)))
        using(var silver=new SolidBrush(Color.FromArgb(221,240,255)))
        using(var gold=new SolidBrush(Color.FromArgb(255,218,145)))
        foreach(string name in new[]{"controls","checkpoint","saved"})
        {
            string file=dir+name+".png";
            if(File.Exists(file))continue;
            bool hint=name=="controls";
            int w=hint?940:386;
            using(var canvas=new Bitmap(w,148))
            using(var g=Graphics.FromImage(canvas))
            {
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                var accent=name=="saved"?gold:silver;
                Panel(g,navy,new Pen(accent,3),6,6,w-12,136,68);
                if(hint)
                {
                    foreach(int x in new[]{48,156})
                    {
                        Panel(g,silver,Pens.White,x,32,90,84,20);
                        int sign=x==48?-1:1;
                        var stroke=new Pen(navy,8){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round};
                        g.DrawLine(stroke,x+21,74,x+69,74);
                        g.DrawLines(stroke,new[]{new Point(x+45,53),new Point(x+45+22*sign,74),new Point(x+45,95)});
                    }
                    g.DrawString("\u79fb\u52d5",font,silver,343,72,center);
                    g.DrawLine(new Pen(silver,2),460,38,460,110);
                    Panel(g,gold,new Pen(gold),521,32,193,84,20);
                    g.DrawString("SPACE",key,navy,617,73,center);
                    g.DrawString("\u8df3\u8e8d",font,silver,806,72,center);
                }
                else
                {
                    var points=new[]{new Point(84,30),new Point(97,62),new Point(125,74),new Point(97,86),new Point(84,118),new Point(71,86),new Point(43,74),new Point(71,62)};
                    if(name=="saved")g.FillPolygon(gold,points);
                    else g.DrawPolygon(new Pen(silver,5),points);
                    g.DrawString(name=="saved"?"\u5df2\u5b58\u9ede":"\u6aa2\u67e5\u9ede",font,accent,241,72,center);
                }
                canvas.Save(file,System.Drawing.Imaging.ImageFormat.Png);
            }
        }
    }
}
