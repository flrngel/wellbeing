using System.Windows;
using System.Windows.Media;

namespace Wellbeing.Art;

public static partial class MotionArt
{
    private static readonly Pen Guide = Stroke(Paint(215, 183, 247, 223), 2.5);

    private static void Monitor(DrawingContext dc, double x, double y, double w, double h, double desk)
    {
        dc.DrawLine(Furniture, P(x, y + h), P(x, desk));
        dc.DrawLine(Outline, P(x - 15, desk), P(x + 15, desk));
        dc.DrawRoundedRectangle(Mist, Outline, new Rect(x - w / 2, y, w, h), 5, 5);
        dc.DrawLine(Quiet, P(x - w / 2, y + h - 9), P(x + w / 2, y + h - 9));
        dc.DrawEllipse(Mint, null, P(x, y + h - 4), 1.8, 1.8);
        dc.DrawLine(Quiet, P(x - w / 2 + 10, y + 18), P(x - w / 2 + 17, y + 11));
        dc.DrawLine(Quiet, P(x - w / 2 + 11, y + 28), P(x - w / 2 + 27, y + 12));
    }

    private static void DrawScreenCenter(DrawingContext dc, double t)
    {
        double a = Ease(t, .09, .82);
        Monitor(dc, Mix(76, 120, a), 32, 96, 57, 103);
        dc.DrawLine(Furniture, P(23, 111), P(217, 111));
        dc.DrawRoundedRectangle(Mist, Fine, new Rect(76, 126, 88, 24), 4, 4);
        dc.DrawLine(Quiet, P(110, 143), P(130, 143));
        for (int i = 0; i < 8; ++i) dc.DrawLine(Quiet, P(89 + i * 9, 134), P(91 + i * 9, 134));
        dc.PushOpacity(1 - Ease(t, .32, .74));
        dc.DrawGeometry(null, Detail, Fixed("M150 59 H186 M178 52 L186 59 178 66"));
        dc.Pop();
        dc.PushOpacity(.25 + .75 * a);
        dc.DrawLine(Guide, P(120, 15), P(120, 23));
        dc.DrawLine(Guide, P(120, 157), P(120, 165));
        dc.Pop();
    }

    private static void DrawScreenHeight(DrawingContext dc, double t)
    {
        var top = Mix(72, 38, Ease(t, .12, .81));
        // Keep the viewer's eye level fixed while the monitor stand extends.
        dc.DrawGeometry(Mist, Outline, Fixed("M22 39 Q41 15 60 39 Q41 63 22 39Z"));
        dc.DrawEllipse(White, null, P(41, 39), 6, 6);
        for (int i = 0; i < 4; ++i) dc.DrawLine(Guide, P(69 + 11 * i, 39), P(74 + 11 * i, 39));
        Monitor(dc, 154, top, 90, 56, 141);
        dc.DrawLine(Furniture, P(61, 149), P(215, 149));
        dc.DrawGeometry(null, Detail, Fixed("M83 116 V72 M75 81 L83 72 91 81"));
    }

    private static void DrawScreenDistance(DrawingContext dc, double t)
    {
        double a = Ease(t, .09, .8);
        double x = Mix(119, 181, a);
        Torso(dc, P(61, 132), P(59, 82), P(64, 55), 2);
        SideArm(dc, P(59, 82), P(71, 113), P(104, 115));
        dc.DrawLine(Furniture, P(97, 123), P(217, 123));
        dc.DrawLine(Furniture, P(x + 13, 71), P(x + 23, 116));
        dc.DrawLine(Outline, P(x + 6, 116), P(x + 34, 116));
        dc.DrawRoundedRectangle(Mist, Outline, new Rect(x, 43, 12, 53), 3, 3);
        dc.DrawLine(Guide, P(71, 28), P(x + 2, 28));
        dc.DrawLine(Guide, P(71, 22), P(71, 34));
        dc.DrawLine(Guide, P(x + 2, 22), P(x + 2, 34));
        dc.DrawGeometry(null, Detail, Fixed("M134 147 H180 M171 140 L180 147 171 154"));
    }

    private static void DrawDocuments(DrawingContext dc, double t)
    {
        var a = Ease(t, .1, .81);
        Monitor(dc, 91, 38, 110, 68, 126);
        dc.DrawLine(Furniture, P(24, 135), P(216, 135));
        dc.PushOpacity(a);
        dc.DrawLine(Furniture, P(191, 93), P(202, 126));
        dc.DrawLine(Furniture, P(171, 126), P(203, 126));
        dc.Pop();
        dc.PushTransform(new TranslateTransform(185, Mix(126, 73, a)));
        dc.PushTransform(new ScaleTransform(1, Mix(.24, 1, a)));
        dc.DrawGeometry(Mist, Outline, Fixed("M-21 28 V-28 H9 L21 -16 V28 Z M9 -28 V-16 H21"));
        for (int i = 0; i < 4; i++)
            dc.DrawLine(Quiet, P(-12, i * 8 - 8), P(i == 3 ? 3 : 12, i * 8 - 8));
        dc.Pop();
        dc.Pop();
        dc.DrawGeometry(null, Detail, Fixed("M219 104 V64 M213 71 L219 64 225 71"));
    }
}
