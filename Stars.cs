using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
static class Stars
{
    static Color C(string s)
    {
        return (Color)ColorConverter.ConvertFromString("#" + s);
    }
    static SolidColorBrush B(string s)
    {
        return new SolidColorBrush(C(s));
    }
    static void Star(DrawingContext d, double x, double y, double r, Brush b)
    {
        d.PushTransform(new TranslateTransform(x, y));
        d.PushTransform(new ScaleTransform(r, r));
        d.DrawGeometry(b, null,
                       Geometry.Parse("M0,-1 Q.08,-.1 .8,0 Q.08,.1 0,1 Q-.08,.1 -.8,0 Q-.08,-.1 0,-1 Z"));
        d.Pop();
        d.Pop();
    }
    public static BitmapSource Mark(int size)
    {
        var v = new DrawingVisual();
        using (var d = v.RenderOpen())
        {
            d.PushTransform(new ScaleTransform(size / 100.0, size / 100.0));
            d.DrawRoundedRectangle(new LinearGradientBrush(C("435096"), C("131739"), 65),
                                   new Pen(B("C6C6FF"), 3), new Rect(3, 3, 94, 94), 28, 28);
            d.DrawEllipse(new LinearGradientBrush(C("FBEEFF"), C("8E99FF"), 63), null, new Point(46, 53), 27,
                          27);
            d.DrawEllipse(new LinearGradientBrush(C("46549B"), C("232A61"), 70), null, new Point(55, 44), 25,
                          25);
            d.DrawGeometry(null, new Pen(B("F6DBFF"), 4), Geometry.Parse("M20,56 C-17,101 111,43 82,39"));
            Star(d, 64, 32, 19, B("FFF2FC"));
            Star(d, 78, 69, 7, B("CDD6FF"));
            Star(d, 24, 21, 5, B("FBEDFF"));
            d.Pop();
        }
        var b = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        b.Render(v);
        b.Freeze();
        return b;
    }
    public static void Export()
    {
        int[] sizes = { 16, 20, 24, 32, 40, 48, 64, 128, 256 };
        using (var w = new BinaryWriter(File.Create("LeftDock.ico")))
        {
            w.Write((short)0);
            w.Write((short)1);
            w.Write((short)sizes.Length);
            int pos = 6 + 16 * sizes.Length;
            foreach (int n in sizes)
            {
                var enc = new PngBitmapEncoder();
                enc.Frames.Add(BitmapFrame.Create(Mark(n)));
                using (var ms = new MemoryStream())
                {
                    enc.Save(ms);
                    var data = ms.ToArray();
                    w.Write((byte)n);
                    w.Write((byte)n);
                    w.Write((short)0);
                    w.Write((short)1);
                    w.Write((short)32);
                    w.Write(data.Length);
                    w.Write(pos);
                    long back = w.BaseStream.Position;
                    w.BaseStream.Position = pos;
                    w.Write(data);
                    pos += data.Length;
                    w.BaseStream.Position = back;
                    if (n == 128)
                        File.WriteAllBytes("mark.png", data);
                }
            }
        }
    }
}
