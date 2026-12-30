using System.Windows;
using System.Windows.Media;
using Wellbeing.Core;

namespace Wellbeing.Art;

/// <summary>Draws a reminder in a transparent 240 by 180 design space.</summary>
public static partial class MotionArt
{
    private static readonly SolidColorBrush White = Paint(255, 255, 255, 255);
    private static readonly SolidColorBrush Soft = Paint(170, 255, 255, 255);
    private static readonly SolidColorBrush Mist = Paint(38, 255, 255, 255);
    private static readonly SolidColorBrush Mint = Paint(255, 183, 247, 223);
    private static readonly SolidColorBrush WaterTint = Paint(120, 183, 247, 223);

    private static readonly Pen Outline = Stroke(White, 4.5);
    private static readonly Pen Fine = Stroke(White, 3);
    private static readonly Pen Quiet = Stroke(Soft, 3);
    private static readonly Pen Detail = Stroke(Mint, 3.3);
    private static readonly Pen Furniture = Stroke(Soft, 4.5);
    private static readonly Pen Limb = Stroke(White, 8);
    private static readonly Pen Leg = Stroke(White, 11);

    public static void Draw(DrawingContext dc, ReminderKind kind, double progress)
    {
        double time = double.IsFinite(progress) ? Math.Clamp(progress, 0, 1) : 1;
        switch (kind)
        {
            case ReminderKind.Blink: DrawBlink(dc, time); break;
            case ReminderKind.Distance: DrawDistance(dc, time); break;
            case ReminderKind.Posture: DrawPosture(dc, time); break;
            case ReminderKind.Feet: DrawFeet(dc, time); break;
            case ReminderKind.Shoulders: DrawShoulders(dc, time); break;
            case ReminderKind.Hands: DrawHands(dc, time); break;
            case ReminderKind.Stand: DrawStand(dc, time); break;
            case ReminderKind.Water: DrawWater(dc, time); break;
        }
    }

    private static SolidColorBrush Paint(byte alpha, byte red, byte green, byte blue)
    {
        var brush = new SolidColorBrush(Color.FromArgb(alpha, red, green, blue));
        brush.Freeze();
        return brush;
    }

    private static Pen Stroke(Brush brush, double width)
    {
        var pen = new Pen(brush, width)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
            LineJoin = PenLineJoin.Round
        };
        pen.Freeze();
        return pen;
    }

    private static StreamGeometry Shape(Action<StreamGeometryContext> draw)
    {
        var geometry = new StreamGeometry();
        using (var path = geometry.Open()) draw(path);
        geometry.Freeze();
        return geometry;
    }

    private static Geometry Fixed(string data)
    {
        var geometry = Geometry.Parse(data);
        geometry.Freeze();
        return geometry;
    }

    private static Point P(double x, double y) => new(x, y);
    private static Point Offset(Point point, double x, double y) => P(point.X + x, point.Y + y);
    private static double Mix(double from, double to, double amount) => from + (to - from) * amount;

    private static double Ease(double time, double start, double end)
    {
        double x = Math.Clamp((time - start) / (end - start), 0, 1);
        return x * x * x * (x * (x * 6 - 15) + 10);
    }

    private static void Begin(StreamGeometryContext g, double x, double y, bool closed = false)
        => g.BeginFigure(P(x, y), closed, closed);
    private static void Line(StreamGeometryContext g, double x, double y)
        => g.LineTo(P(x, y), true, true);
    private static void Cubic(StreamGeometryContext g, double x1, double y1, double x2, double y2, double x, double y)
        => g.BezierTo(P(x1, y1), P(x2, y2), P(x, y), true, true);

    private static void Curve(DrawingContext dc, Pen pen, Point a, Point b, Point c, Point d)
        => dc.DrawGeometry(null, pen, Shape(g =>
        {
            g.BeginFigure(a, false, false);
            g.BezierTo(b, c, d, true, true);
        }));
}
