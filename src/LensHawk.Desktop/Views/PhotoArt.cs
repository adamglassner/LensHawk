using System.Windows;
using System.Windows.Media;
using LensHawk.Models;

namespace LensHawk.Views;

/// <summary>
/// Draws a stand-in picture for each sample photo (sky gradient, sun or moon, and mountains, a lake, a forest, dunes, a
/// city, a beach, a field or snow) plus a made-up RGB histogram. Real photos and their thumbnails come with importing,
/// which is coming soon. Drawings are cached and frozen, so the grid and filmstrip can reuse them.
/// </summary>
public static class PhotoArt
{
    private static readonly Dictionary<string, DrawingImage> Cache = [];
    private static readonly Dictionary<string, DrawingImage> HistoCache = [];

    public static Color ParseColor(string hex) => (Color)ColorConverter.ConvertFromString(hex);

    public static SolidColorBrush Solid(string hex) => Solid(ParseColor(hex));

    public static SolidColorBrush Solid(Color c, byte alpha = 255)
    {
        var b = new SolidColorBrush(Color.FromArgb(alpha, c.R, c.G, c.B));
        b.Freeze();
        return b;
    }

    public static Color Mix(Color a, Color b, double t) => Color.FromRgb(
        (byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));

    /// <summary>The photo's picture at its own aspect ratio, as a vector drawing that stays sharp at any size.</summary>
    public static DrawingImage Picture(Photo p)
    {
        if (Cache.TryGetValue(p.FileName, out var cached)) return cached;
        double w = 300 * Math.Max(1, p.Aspect), h = 300 * Math.Max(1, 1 / p.Aspect);
        var img = new DrawingImage(Draw(p, w, h));
        img.Freeze();
        Cache[p.FileName] = img;
        return img;
    }

    private static DrawingGroup Draw(Photo p, double w, double h)
    {
        var group = new DrawingGroup();
        using (var dc = group.Open()) Paint(dc, p, w, h);
        group.Freeze();
        return group;
    }

    private static void Paint(DrawingContext dc, Photo p, double w, double h)
    {
        var top = ParseColor(p.SkyTop);
        var bottom = ParseColor(p.SkyBottom);
        var land = ParseColor(p.Land);
        var sun = ParseColor(p.Sun);
        var rnd = new Random(p.FileName.Sum(c => c));
        dc.PushClip(new RectangleGeometry(new Rect(0, 0, w, h)));

        var sky = new LinearGradientBrush(top, bottom, 90);
        sky.Freeze();
        dc.DrawRectangle(sky, null, new Rect(0, 0, w, h));

        bool night = p.Scene == Scene.City || (top.R + top.G + top.B) < 120;
        var sunCenter = new Point(w * (0.2 + rnd.NextDouble() * 0.6), h * (0.18 + rnd.NextDouble() * 0.18));
        double sunR = Math.Min(w, h) * (night ? 0.05 : 0.08);
        var glow = new RadialGradientBrush(Color.FromArgb(night ? (byte)60 : (byte)140, sun.R, sun.G, sun.B), Color.FromArgb(0, sun.R, sun.G, sun.B));
        glow.Freeze();
        dc.DrawEllipse(glow, null, sunCenter, sunR * 4, sunR * 4);
        dc.DrawEllipse(Solid(sun, night ? (byte)200 : (byte)240), null, sunCenter, sunR, sunR);
        if (night)
            for (int i = 0; i < 40; i++)
                dc.DrawEllipse(Solid(Colors.White, (byte)(80 + rnd.Next(150))), null, new Point(w * rnd.NextDouble(), h * rnd.NextDouble() * 0.55), 0.8 + rnd.NextDouble(), 0.8 + rnd.NextDouble());

        var dark = Mix(land, Colors.Black, 0.45);
        var light = Mix(land, Colors.White, 0.25);
        switch (p.Scene)
        {
            case Scene.Mountains:
                Ridge(dc, w, h, 0.42, 0.22, 5, Mix(land, bottom, 0.45), rnd);
                Ridge(dc, w, h, 0.55, 0.18, 7, land, rnd, snowCaps: true);
                Ridge(dc, w, h, 0.78, 0.08, 9, dark, rnd);
                break;
            case Scene.Lake:
                Ridge(dc, w, h, 0.45, 0.16, 6, land, rnd);
                var water = new LinearGradientBrush(Mix(bottom, land, 0.3), Mix(top, Colors.Black, 0.2), 90);
                water.Freeze();
                dc.DrawRectangle(water, null, new Rect(0, h * 0.6, w, h * 0.4));
                for (int i = 0; i < 9; i++)
                    dc.DrawRectangle(Solid(sun, (byte)(70 + rnd.Next(90))), null, new Rect(sunCenter.X - w * (0.02 + rnd.NextDouble() * 0.06), h * (0.63 + i * 0.04), w * (0.04 + rnd.NextDouble() * 0.12), h * 0.008));
                break;
            case Scene.Forest:
                dc.DrawRectangle(Solid(dark), null, new Rect(0, h * 0.78, w, h * 0.22));
                for (int i = 0; i < 26; i++)
                {
                    double x = w * rnd.NextDouble(), th = h * (0.25 + rnd.NextDouble() * 0.35), tw = th * 0.38;
                    double baseY = h * (0.8 + rnd.NextDouble() * 0.12);
                    Tri(dc, new Point(x, baseY - th), new Point(x - tw / 2, baseY), new Point(x + tw / 2, baseY), i % 3 == 0 ? light : i % 3 == 1 ? land : dark);
                }
                break;
            case Scene.Desert:
                Dune(dc, w, h, 0.62, Mix(land, bottom, 0.35));
                Dune(dc, w, h, 0.74, land);
                for (int i = 0; i < 3; i++)
                {
                    double x = w * (0.15 + i * 0.3 + rnd.NextDouble() * 0.1), bw = w * (0.06 + rnd.NextDouble() * 0.05), bh = h * (0.16 + rnd.NextDouble() * 0.14);
                    dc.DrawRectangle(Solid(dark), null, new Rect(x, h * 0.66 - bh, bw, bh + 4));
                }
                var road = new StreamGeometry();
                using (var g = road.Open())
                {
                    g.BeginFigure(new Point(w * 0.46, h), true, true);
                    g.LineTo(new Point(w * 0.495, h * 0.7), true, false);
                    g.LineTo(new Point(w * 0.505, h * 0.7), true, false);
                    g.LineTo(new Point(w * 0.6, h), true, false);
                }
                road.Freeze();
                dc.DrawGeometry(Solid(Color.FromRgb(40, 36, 34)), null, road);
                break;
            case Scene.City:
                for (int layer = 0; layer < 2; layer++)
                {
                    double x = -10;
                    while (x < w)
                    {
                        double bw = w * (0.05 + rnd.NextDouble() * 0.08), bh = h * (layer == 0 ? 0.35 + rnd.NextDouble() * 0.3 : 0.2 + rnd.NextDouble() * 0.25);
                        var c = layer == 0 ? Mix(land, top, 0.35) : land;
                        dc.DrawRectangle(Solid(c), null, new Rect(x, h - bh, bw, bh));
                        for (int k = 0; k < (int)(bh / 9); k++)
                            if (rnd.NextDouble() < 0.4)
                                dc.DrawRectangle(Solid(sun, (byte)(120 + rnd.Next(120))), null, new Rect(x + bw * (0.15 + rnd.NextDouble() * 0.6), h - bh + 6 + k * 9, 2.6, 3.2));
                        x += bw + (layer == 0 ? 2 : 6);
                    }
                }
                break;
            case Scene.Beach:
                var sea = new LinearGradientBrush(Mix(top, bottom, 0.4), Mix(top, Colors.Black, 0.25), 90);
                sea.Freeze();
                dc.DrawRectangle(sea, null, new Rect(0, h * 0.58, w, h * 0.42));
                Dune(dc, w, h, 0.8, land);
                for (int i = 0; i < 5; i++)
                    dc.DrawRectangle(Solid(Colors.White, 110), null, new Rect(w * rnd.NextDouble(), h * (0.62 + i * 0.03), w * 0.12, 1.4));
                break;
            case Scene.Field:
                Dune(dc, w, h, 0.64, Mix(land, Colors.White, 0.15));
                Dune(dc, w, h, 0.76, land);
                for (int i = 0; i < 60; i++)
                    dc.DrawEllipse(Solid(i % 2 == 0 ? Color.FromRgb(250, 220, 90) : Color.FromRgb(240, 120, 140), 220), null, new Point(w * rnd.NextDouble(), h * (0.78 + rnd.NextDouble() * 0.2)), 1.6, 1.6);
                break;
            case Scene.Snow:
                Ridge(dc, w, h, 0.5, 0.16, 6, Mix(top, Colors.White, 0.55), rnd);
                Dune(dc, w, h, 0.7, land);
                for (int i = 0; i < 8; i++)
                {
                    double x = w * rnd.NextDouble(), th = h * 0.14, baseY = h * (0.72 + rnd.NextDouble() * 0.05);
                    Tri(dc, new Point(x, baseY - th), new Point(x - th * 0.2, baseY), new Point(x + th * 0.2, baseY), Mix(dark, Colors.Black, 0.3));
                }
                break;
        }
        dc.Pop();
    }

    private static void Ridge(DrawingContext dc, double w, double h, double baseY, double amp, int peaks, Color color, Random rnd, bool snowCaps = false)
    {
        var geo = new StreamGeometry();
        var tops = new List<Point>();
        using (var g = geo.Open())
        {
            g.BeginFigure(new Point(0, h), true, true);
            for (int i = 0; i <= peaks * 2; i++)
            {
                double x = w * i / (peaks * 2);
                double y = h * (baseY + (i % 2 == 0 ? amp * (0.1 + rnd.NextDouble() * 0.4) : -amp * (0.3 + rnd.NextDouble() * 0.7)) * 0.6);
                g.LineTo(new Point(x, y), true, true);
                if (i % 2 == 1) tops.Add(new Point(x, y));
            }
            g.LineTo(new Point(w, h), true, true);
        }
        geo.Freeze();
        dc.DrawGeometry(Solid(color), null, geo);
        if (snowCaps)
            foreach (var t in tops)
                Tri(dc, t, new Point(t.X - w * 0.025, t.Y + h * 0.05), new Point(t.X + w * 0.025, t.Y + h * 0.05), Color.FromRgb(245, 245, 250));
    }

    private static void Dune(DrawingContext dc, double w, double h, double baseY, Color color)
    {
        var geo = new StreamGeometry();
        using (var g = geo.Open())
        {
            g.BeginFigure(new Point(0, h), true, true);
            g.LineTo(new Point(0, h * baseY), true, false);
            g.BezierTo(new Point(w * 0.3, h * (baseY - 0.07)), new Point(w * 0.6, h * (baseY + 0.06)), new Point(w, h * (baseY - 0.03)), true, false);
            g.LineTo(new Point(w, h), true, false);
        }
        geo.Freeze();
        dc.DrawGeometry(Solid(color), null, geo);
    }

    private static void Tri(DrawingContext dc, Point a, Point b, Point c, Color color)
    {
        var geo = new StreamGeometry();
        using (var g = geo.Open())
        {
            g.BeginFigure(a, true, true);
            g.LineTo(b, true, false);
            g.LineTo(c, true, false);
        }
        geo.Freeze();
        dc.DrawGeometry(Solid(color), null, geo);
    }

    /// <summary>A made-up RGB histogram that roughly follows the photo's colors (bright skies push it right).</summary>
    public static DrawingImage Histogram(Photo p)
    {
        if (HistoCache.TryGetValue(p.FileName, out var cached)) return cached;
        const double W = 256, H = 100;
        var top = ParseColor(p.SkyTop);
        var bottom = ParseColor(p.SkyBottom);
        var land = ParseColor(p.Land);
        var group = new DrawingGroup();
        using (var dc = group.Open())
        {
            dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, W, H));
            Func<Color, byte>[] channels = [c => c.R, c => c.G, c => c.B];
            Color[] tints = [Color.FromArgb(150, 239, 68, 68), Color.FromArgb(150, 34, 197, 94), Color.FromArgb(150, 59, 130, 246)];
            for (int ch = 0; ch < 3; ch++)
            {
                double[] peaks = [channels[ch](land) / 255.0, channels[ch](top) / 255.0, channels[ch](bottom) / 255.0];
                double[] weights = [0.9, 0.55, 0.7];
                var geo = new StreamGeometry();
                using (var g = geo.Open())
                {
                    g.BeginFigure(new Point(0, H), true, true);
                    for (int x = 0; x <= W; x += 2)
                    {
                        double t = x / W, y = 0;
                        for (int k = 0; k < 3; k++) y += weights[k] * Math.Exp(-Math.Pow((t - peaks[k]) / 0.09, 2));
                        y += 0.04 * Math.Abs(Math.Sin(x * 0.21 + ch));
                        g.LineTo(new Point(x, H - Math.Min(1, y * 0.85) * H * 0.95), true, false);
                    }
                    g.LineTo(new Point(W, H), true, false);
                }
                geo.Freeze();
                var brush = new SolidColorBrush(tints[ch]);
                brush.Freeze();
                dc.DrawGeometry(brush, null, geo);
            }
        }
        group.Freeze();
        var img = new DrawingImage(group);
        img.Freeze();
        HistoCache[p.FileName] = img;
        return img;
    }
}
