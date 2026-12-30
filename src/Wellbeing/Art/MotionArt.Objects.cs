using System.Windows.Media;

namespace Wellbeing.Art;

public static partial class MotionArt
{
    private static readonly Geometry Iris = Fixed("F0 M 120,69 A 24,24 0 1 1 119.99,69 Z M 120,80 A 13,13 0 1 1 119.99,80 Z");
    private static readonly Geometry Ridge = Fixed("M 60,115 C 75,106 82,98 92,90 Q 96,86 100,89 L 110,96 135,68 Q 139,63 143,68 L 181,108");
    private static readonly Geometry Snow = Fixed("M 128,77 L 135,80 141,76 147,81 151,79");
    private static readonly Geometry Glass = Fixed("M 82,45 L 90,136 Q 91,143 98,144 Q 120,148 142,144 Q 149,143 150,136 L 158,45");

    private static void DrawBlink(DrawingContext dc, double t)
    {
        double shut = Ease(t, .18, .39) - Ease(t, .49, .78);
        double upper = Mix(45, 109, shut);
        double lower = Mix(132, 109, shut);
        var eye = Shape(g =>
        {
            Begin(g, 52, 91, true);
            Cubic(g, 90, upper, 146, upper - 2, 188, 91);
            Cubic(g, 147, lower, 94, lower + 1, 52, 91);
        });
        dc.DrawGeometry(Mist, null, eye);
        dc.PushClip(eye);
        dc.DrawGeometry(White, null, Iris);
        dc.DrawEllipse(Mint, null, P(125, 86), 4, 4);
        dc.Pop();
        dc.DrawGeometry(null, Outline, eye);
        Curve(dc, Quiet, P(66, 69 + 12 * shut), P(92, 48 + 13 * shut), P(124, 45 + 16 * shut), P(146, 51 + 17 * shut));
        Curve(dc, Detail, P(105, 130 - 9 * shut), P(115, 133 - 9 * shut), P(127, 133 - 9 * shut), P(137, 130 - 9 * shut));
    }

    private static void DrawDistance(DrawingContext dc, double t)
    {
        double far = Ease(t, .08, .83);
        // The foreground drops out of the sight line as the distant peaks come into view.
        double near = Mix(-10, 6, far);
        var skyline = Shape(g =>
        {
            Begin(g, 49, 35, true); Line(g, 191, 35); Line(g, 191, 100 + near);
            Cubic(g, 161, 94 + near, 141, 109 + near, 121, 115 + near);
            Cubic(g, 101, 102 + near, 79, 103 + near, 55, 116 + near);
        });
        dc.PushClip(skyline);
        dc.PushTransform(new TranslateTransform(0, Mix(9, 0, far)));
        dc.DrawEllipse(null, Detail, P(94, Mix(73, 62, far)), 9, 9);
        dc.DrawGeometry(null, Fine, Ridge);
        dc.DrawGeometry(null, Quiet, Snow);
        dc.Pop();
        dc.Pop();
        dc.PushTransform(new TranslateTransform(0, near));
        dc.DrawGeometry(null, Outline, Shape(g =>
        {
            Begin(g, 55, 116);
            Cubic(g, 79, 103, 101, 102, 121, 115);
            Cubic(g, 137, 125, 150, 128, 164, 127);
        }));
        Curve(dc, Fine, P(121, 115), P(141, 109), P(161, 94), P(185, 100));
        dc.Pop();
        // Four open corner marks frame a viewfinder without painting a backdrop.
        dc.DrawGeometry(null, Quiet, Shape(g =>
        {
            double inset = Mix(7, 0, far);
            Begin(g, 47 + inset, 65); Line(g, 47 + inset, 52); Cubic(g, 47 + inset, 48, 49 + inset, 46, 53 + inset, 46); Line(g, 65 + inset, 46);
            Begin(g, 175 - inset, 46); Line(g, 187 - inset, 46); Cubic(g, 191 - inset, 46, 193 - inset, 48, 193 - inset, 52); Line(g, 193 - inset, 65);
            Begin(g, 47 + inset, 122); Line(g, 47 + inset, 134); Cubic(g, 47 + inset, 139, 49 + inset, 141, 54 + inset, 141); Line(g, 65 + inset, 141);
            Begin(g, 175 - inset, 141); Line(g, 186 - inset, 141); Cubic(g, 191 - inset, 141, 193 - inset, 139, 193 - inset, 134); Line(g, 193 - inset, 122);
        }));
    }

    private static void DrawWater(DrawingContext dc, double t)
    {
        double fill = Ease(t, .16, .8);
        double y = Mix(111, 75, fill);
        double wave = 3.8 * Math.Sin(t * Math.PI * 5) * Math.Sin(Math.PI * fill);
        double left = 82 + (y - 45) * 8 / 91;
        double right = 240 - left;
        var liquid = Shape(g =>
        {
            Begin(g, left, y, true);
            Cubic(g, 104, y - 5 - wave, 135, y + 6 + wave, right, y - 1);
            Line(g, 149, 136); Cubic(g, 148, 144, 144, 144, 139, 145);
            Cubic(g, 126, 147, 111, 146, 101, 145); Cubic(g, 94, 144, 91, 143, 91, 136);
        });
        dc.DrawGeometry(WaterTint, null, liquid);
        Curve(dc, Detail, P(left, y), P(104, y - 5 - wave), P(135, y + 6 + wave), P(right, y - 1));
        dc.DrawGeometry(null, Outline, Glass);
        dc.DrawEllipse(null, Outline, P(120, 45), 38, 6.5);
        Curve(dc, Fine, P(94, 61), P(94, 64), P(95, 74), P(95.5, 78));
    }
}
