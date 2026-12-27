using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

// Background for a single chapter. The moving frame is inset by FFmpeg.
class ReelCard {
    static void Paw(Graphics g,Brush fill) {
        var state=g.Save();
        g.TranslateTransform(85,54);
        g.RotateTransform(-14);
        for(int i=0;i<4;i++) {
            int dy=(i==0||i==3)?-9:-18;
            g.FillEllipse(fill,-19+10*i,dy,8,11);
        }
        g.FillClosedCurve(fill,new[]{new Point(-13,12),new Point(-10,4),new Point(0,-2),
            new Point(10,4),new Point(13,12),new Point(0,13)},FillMode.Winding,.65f);
        g.Restore(state);
    }
    static void Main(string[] args) {
        int page=int.Parse(args[1]),total=int.Parse(args[2]);
        using(var frame=new Bitmap(1280,720,PixelFormat.Format24bppRgb))
        using(var g=Graphics.FromImage(frame))
        using(var logo=new Font("Georgia",33,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var title=new Font("Microsoft JhengHei UI",39,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var caption=new Font("Microsoft JhengHei UI",26,FontStyle.Regular,GraphicsUnit.Pixel))
        using(var number=new Font("Segoe UI",21,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var brown=new SolidBrush(Color.FromArgb(68,39,44)))
        using(var soft=new SolidBrush(Color.FromArgb(111,83,77)))
        using(var salmon=new SolidBrush(Color.FromArgb(212,94,66)))
        using(var faint=new SolidBrush(Color.FromArgb(234,217,195))) {
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            g.Clear(Color.FromArgb(255,249,237));
            Paw(g,salmon);
            g.DrawString("Pawstep",logo,brown,111,31);
            g.DrawString(page.ToString("00")+"  /  "+total.ToString("00"),number,soft,1119,37);
            for(int j=0;j<total;j++)
                g.FillEllipse(j+1==page?salmon:faint,1092-(total-1-j)*22,47,10,10);
            g.FillRectangle(faint,64,99,1152,2);
            g.FillRectangle(faint,64,575,1152,2);
            g.DrawString(args[3],title,brown,63,615);
            g.DrawString(args[4],caption,soft,1208-g.MeasureString(args[4],caption).Width,627);
            frame.Save(args[0],ImageFormat.Png);
        }
    }
}
