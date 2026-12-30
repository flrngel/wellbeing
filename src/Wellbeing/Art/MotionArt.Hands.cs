using System.Windows.Media;

namespace Wellbeing.Art;

public static partial class MotionArt
{
    private static void DrawHands(DrawingContext dc, double t)
    {
        // The fingers uncurl from thumb to little finger. A shared contour keeps the webbing continuous.
        double thumb = Ease(t, .10, .66);
        double index = Ease(t, .15, .71);
        double middle = Ease(t, .20, .76);
        double ring = Ease(t, .25, .81);
        double pinky = Ease(t, .30, .86);
        double thumbX = Mix(86, 73, thumb);
        double thumbY = Mix(97, 82, thumb);
        double i = Mix(80, 44, index);
        double m = Mix(74, 32, middle);
        double r = Mix(76, 40, ring);
        double p = Mix(85, 58, pinky);
        var hand = Shape(g =>
        {
            Begin(g, 104, 148);
            Cubic(g, 105, 140, 101, 135, 95, 128);
            Cubic(g, 90, 122, thumbX + 7, thumbY + 17, thumbX, thumbY + 5);
            Cubic(g, thumbX - 4, thumbY - 3, thumbX + 3, thumbY - 8, thumbX + 9, thumbY - 1);
            Line(g, 95, 97);
            Cubic(g, 98, 101, 100, 99, 99, 93);
            Line(g, 94, i + 7);
            Cubic(g, 92, i - 3, 103, i - 6, 106, i + 4);
            Line(g, 112, 80);
            Cubic(g, 112.5, 83, 114, 83, 114, 79);
            Line(g, 112, m + 7);
            Cubic(g, 111, m - 4, 123, m - 5, 124, m + 5);
            Line(g, 127, 78);
            Cubic(g, 127, 81, 129, 81, 129, 78);
            Line(g, 131, r + 6);
            Cubic(g, 132, r - 4, 143, r - 3, 143, r + 7);
            Line(g, 142, 85);
            Cubic(g, 142, 88, 144, 88, 145, 85);
            Line(g, 150, p + 5);
            Cubic(g, 152, p - 4, 162, p - 2, 161, p + 7);
            Line(g, 157, 105);
            Cubic(g, 156, 116, 153, 124, 147, 133);
            Cubic(g, 143, 140, 143, 144, 143, 148);
        });
        dc.DrawGeometry(null, Outline, hand);
        Curve(dc, Quiet, P(99, 102), P(104, 103), P(111, 110), P(111, 118));
        Curve(dc, Quiet, P(116, 100), P(124, 100), P(132, 97), P(137, 94));
        // Small extension marks clear the fingertips even in the fully open pose.
        dc.PushOpacity(.3 + .7 * pinky);
        dc.DrawGeometry(null, Detail, Shape(g =>
        {
            Begin(g, 165, 45); Cubic(g, 169, 47, 172, 51, 173, 56);
            Begin(g, 173, 39); Cubic(g, 179, 43, 183, 49, 184, 57);
        }));
        dc.Pop();
    }
}
