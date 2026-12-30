using System.Windows;
using System.Windows.Media;

namespace Wellbeing.Art;

public static partial class MotionArt
{
    private static readonly Pen ArmCuePen = Stroke(Paint(255, 183, 247, 223), 2.7);
    private static readonly Pen ArmKeyPen = Stroke(Paint(170, 255, 255, 255), 2);
    private static readonly Geometry ArmProfileHand = Fixed(
        "M 0,-6 C 12,-6 24,-13 35,-11 Q 42,-11 48,-6 L 61,5 Q 64,8 61,10 Q 58,13 54,10 L 41,2 " +
        "M 51,8 L 54,13 Q 54,17 50,17 Q 47,17 42,11 L 34,6 " +
        "M 0,6 C 10,5 17,10 25,11 Q 31,11 37,15 Q 43,19 45,15 Q 47,12 41,9 L 32,3");
    private static readonly Geometry ArmHead = Fixed(
        "M 106,43 C 103,30 110,23 120,23 C 132,23 138,32 135,43 Q 133,58 121,61 Q 110,59 106,43 Z " +
        "M 107,37 Q 113,39 123,31");

    // The arrowhead follows the tangent of the cue, including when the figure is mirrored.
    private static void ArmArrow(DrawingContext dc, Point start, Point control, Point end)
    {
        Vector axis = control - end;
        axis.Normalize();
        var normal = new Vector(-axis.Y, axis.X);
        dc.DrawGeometry(null, ArmCuePen, Shape(g =>
        {
            g.BeginFigure(start, false, false);
            g.QuadraticBezierTo(control, end, true, true);
            g.BeginFigure(end + 6 * axis + 4 * normal, false, false);
            g.LineTo(end, true, true);
            g.LineTo(end + 6 * axis - 4 * normal, true, true);
        }));
    }

    private static void DrawElbowsIn(DrawingContext dc, double t)
    {
        double relax = Ease(t, .09, .82);
        dc.DrawGeometry(Mist, Outline, ArmHead);
        dc.DrawGeometry(null, Fine, Shape(g =>
        {
            Begin(g, 113, 59); Cubic(g, 114, 68, 107, 68, 102, 69);
            Begin(g, 127, 59); Cubic(g, 126, 68, 133, 68, 138, 69);
            Begin(g, 105, 69); Cubic(g, 109, 81, 131, 81, 135, 69);
            Begin(g, 99, 98); Cubic(g, 101, 111, 102, 122, 100, 145);
            Begin(g, 141, 98); Cubic(g, 139, 111, 138, 122, 140, 145);
        }));
        for (int side = 0; side < 2; side++)
        {
            if (side == 1) dc.PushTransform(new ScaleTransform(-1, 1, 120, 0));
            double x = Mix(53, 80, relax);
            double y = Mix(106, 121, relax);
            double wrist = Mix(88, 91, relax);
            dc.DrawGeometry(Mist, Fine, Shape(g =>
            {
                Begin(g, 105, 68);
                Cubic(g, 98, 68, 92, 69, 88, 74);
                Cubic(g, 81, 82, x + 4, y - 9, x - 1, y - 3);
                Cubic(g, x - 8, y + 7, x, y + 12, x + 8, y + 11);
                Line(g, wrist + 1, 135);
                Cubic(g, wrist + 5, 137, wrist + 10, 140, wrist + 13, 137);
                Cubic(g, wrist + 15, 134, wrist + 9, 130, wrist + 7, 128);
                Cubic(g, wrist + 10, 129, wrist + 13, 131, wrist + 14, 128);
                Line(g, wrist + 9, 123);
                Cubic(g, wrist + 6, 119, wrist + 1, 120, wrist - 2, 122);
                Line(g, x + 13, y + 1);
                Cubic(g, x + 20, y - 6, 94, 95, 98, 87);
            }));
            ArmArrow(dc, P(x - 22, y + 12), P(x - 20, y + 18), P(x - 9, y + 19));
            if (side == 1) dc.Pop();
        }
    }

    private static void ArmSideHand(DrawingContext dc, Point wrist, double angle, double scale)
    {
        dc.PushTransform(new TranslateTransform(wrist.X, wrist.Y));
        dc.PushTransform(new RotateTransform(angle));
        dc.PushTransform(new ScaleTransform(scale, scale));
        dc.DrawGeometry(null, Fine, ArmProfileHand);
        dc.Pop();
        dc.Pop();
        dc.Pop();
    }

    private static void DrawForearms(DrawingContext dc, double t)
    {
        double settle = Ease(t, .1, .81);
        double y = Mix(91, 114, settle);
        var wrist = P(143, y - 4);
        dc.DrawRoundedRectangle(Mist, Quiet, new Rect(69, 123, 80, 10), 5, 5);
        dc.DrawLine(Furniture, P(91, 134), P(91, 151));
        dc.DrawLine(Quiet, P(171, 125), P(212, 125));
        dc.DrawGeometry(null, Outline, Shape(g =>
        {
            Begin(g, 53, 39); Cubic(g, 55, 60, 60, y - 14, 68, y + 3);
            Cubic(g, 71, y + 9, 77, y + 9, 85, y + 8);
            Cubic(g, 105, y + 9, 124, y + 3, wrist.X, wrist.Y + 5);
            Begin(g, 76, 37); Cubic(g, 78, 52, 79, y - 13, 84, y - 7);
            Cubic(g, 99, y - 9, 122, y - 10, wrist.X, wrist.Y - 5);
        }));
        Curve(dc, Quiet, P(58, 56), P(66, 58), P(72, 56), P(77, 53));
        ArmSideHand(dc, wrist, 0, .83);
        ArmArrow(dc, P(110, 60 + settle * 5), P(111, 69 + settle * 5), P(110, 80 + settle * 5));
    }

    private static void ArmSideForearm(DrawingContext dc, Point wrist, double angle)
    {
        double a = angle * Math.PI / 180;
        var upper = Offset(wrist, 6 * Math.Sin(a), -6 * Math.Cos(a));
        var lower = Offset(wrist, -6 * Math.Sin(a), 6 * Math.Cos(a));
        dc.DrawGeometry(null, Outline, Shape(g =>
        {
            Begin(g, 38, wrist.Y - 11);
            Cubic(g, 62, wrist.Y - 13, 98, wrist.Y - 6, upper.X, upper.Y);
            Begin(g, 38, wrist.Y + 12);
            Cubic(g, 64, wrist.Y + 15, 100, wrist.Y + 6, lower.X, lower.Y);
        }));
        ArmSideHand(dc, wrist, angle, 1);
    }

    private static void DrawWristLevel(DrawingContext dc, double t)
    {
        double align = Ease(t, .08, .83);
        double angle = Mix(-29, 0, align);
        ArmSideForearm(dc, P(125, 96), angle);
        dc.DrawGeometry(Mist, Quiet, Shape(g =>
        {
            Begin(g, 143, 116, true); Line(g, 211, 116); Line(g, 211, 122); Line(g, 141, 122);
        }));
        for (int key = 0; key < 5; key++)
        {
            double x = 148 + 13 * key;
            dc.DrawLine(ArmKeyPen, P(x, 113), P(x + 8, 113));
        }
        ArmArrow(dc, P(180, 51), P(192, 57), P(194, 72 + 7 * align));
    }

    // Right hand seen from above. Coordinates are relative to the wrist crease.
    private static readonly Geometry ArmDorsalHand = Fixed(
        "M -10,1 C -12,-7 -21,-14 -25,-23 Q -28,-28 -24,-30 Q -21,-32 -17,-27 L -12,-22 " +
        "Q -10,-20 -11,-28 L -12,-49 Q -12,-55 -8,-55 Q -4,-56 -4,-50 L -2,-35 " +
        "L -2,-55 Q -2,-61 2,-61 Q 6,-61 6,-55 L 7,-36 L 9,-52 Q 10,-57 14,-55 Q 17,-54 16,-49 " +
        "L 15,-32 L 18,-42 Q 20,-47 23,-45 Q 26,-44 24,-38 L 20,-20 C 18,-11 12,-6 10,1");
    private static readonly Geometry ArmWristCrease = Fixed("M -6,-3 Q 0,-1 5,-4");

    private static void DrawWristSide(DrawingContext dc, double t)
    {
        double align = Ease(t, .08, .82);
        double angle = Mix(34, 0, align);
        var wrist = P(120, 103);
        dc.PushTransform(new RotateTransform(angle, wrist.X, wrist.Y));
        dc.PushTransform(new TranslateTransform(wrist.X, wrist.Y));
        dc.DrawGeometry(null, Fine, ArmDorsalHand);
        dc.DrawGeometry(null, ArmKeyPen, ArmWristCrease);
        dc.Pop();
        dc.Pop();
        var rotation = new RotateTransform(angle, wrist.X, wrist.Y);
        var left = rotation.Transform(Offset(wrist, -10, 1));
        var right = rotation.Transform(Offset(wrist, 10, 1));
        Curve(dc, Fine, P(104, 152), P(105, 136), P(111, 111), left);
        Curve(dc, Fine, P(136, 152), P(135, 134), P(129, 112), right);
        ArmArrow(dc, P(166 - 10 * align, 49), P(157 - 10 * align, 34), P(144 - 10 * align, 32));
    }

    private static void DrawDeskEdge(DrawingContext dc, double t)
    {
        double lift = Ease(t, .08, .79);
        double y = Mix(104, 87, lift);
        dc.DrawGeometry(null, Furniture, Shape(g =>
        {
            Begin(g, 103, 145); Line(g, 103, 111); Line(g, 208, 111);
            Begin(g, 109, 118); Line(g, 207, 118);
        }));
        ArmSideForearm(dc, P(127, y - 2), Mix(-11, 0, lift));
        ArmArrow(dc, P(81, 139), P(79, 129), P(81, 119 - lift * 7));
        dc.PushOpacity(1 - lift);
        dc.DrawGeometry(null, ArmCuePen, Shape(g =>
        {
            Begin(g, 94, 120); Line(g, 91, 124);
            Begin(g, 98, 124); Line(g, 97, 129);
        }));
        dc.Pop();
    }
    private static void DrawMouseGrip(DrawingContext dc, double t)
    {
        double release = Ease(t, .10, .78);
        // Side view. The mouse stays planted while the knuckles descend and the index uncurls.
        dc.DrawGeometry(Mist, Quiet, Shape(g =>
        {
            Begin(g, 101, 126, true);
            Cubic(g, 102, 112, 113, 98, 131, 96);
            Cubic(g, 154, 92, 180, 103, 185, 119);
            Cubic(g, 188, 127, 183, 131, 173, 131);
            Line(g, 112, 131); Cubic(g, 105, 131, 102, 130, 101, 126);
        }));
        double knuckleX = Mix(132, 143, release);
        double knuckleY = Mix(57, 81, release);
        double tipX = Mix(157, 180, release);
        double tipY = Mix(109, 106, release);
        dc.DrawGeometry(null, Outline, Shape(g =>
        {
            Begin(g, 40, 97);
            Cubic(g, 64, 98, 79, 96, 91, 91);
            Cubic(g, 106, 83, knuckleX - 11, knuckleY, knuckleX, knuckleY);
            Cubic(g, knuckleX + 10, knuckleY - 1, tipX - 8, knuckleY + 12, tipX - 4, knuckleY + 20);
            Cubic(g, tipX - 1, knuckleY + 27, tipX + 5, tipY - 3, tipX + 1, tipY);
            Cubic(g, tipX - 3, tipY + 3, tipX - 6, tipY - 2, tipX - 10, tipY - 9);
            Cubic(g, tipX - 15, tipY - 16, knuckleX + 2, knuckleY + 9, knuckleX - 2, knuckleY + 13);
            Begin(g, 40, 117);
            Cubic(g, 66, 117, 83, 109, 98, 112);
            Cubic(g, 111, 115, 124, 123 - 4 * release, 134 + 5 * release, 123 - 5 * release);
            Cubic(g, 141 + 5 * release, 123 - 5 * release, 145 + 5 * release, 117 - 5 * release, 138 + 4 * release, 113 - 4 * release);
            Line(g, 121 + 3 * release, 102 - 2 * release);
        }));
        Curve(dc, Fine, P(knuckleX - 6, knuckleY + 11), P(knuckleX + 2, knuckleY + 8),
            P(tipX - 17, tipY - 10), P(tipX - 14, tipY - 5));
        ArmArrow(dc, P(150, 43 + 4 * release), P(164, 45 + 4 * release), P(171, 56 + 5 * release));
    }

    private static void ArmKeyboard(DrawingContext dc, Rect rect)
    {
        dc.DrawRoundedRectangle(Mist, Quiet, rect, 5, 5);
        double step = (rect.Width - 12) / 7;
        for (int row = 0; row < 2; row++)
        {
            double y = rect.Top + 7 + row * (rect.Height - 14) / 2;
            for (int column = 0; column < 7; column++)
            {
                double x = rect.Left + 6 + column * step;
                dc.DrawLine(ArmKeyPen, P(x, y), P(x + step * .56, y));
            }
        }
        dc.DrawLine(ArmKeyPen, P(rect.Left + rect.Width * .32, rect.Bottom - 5),
            P(rect.Left + rect.Width * .67, rect.Bottom - 5));
    }

    private static void ArmSmallHand(DrawingContext dc, Point wrist, double angle, double scale, bool left)
    {
        dc.PushTransform(new TranslateTransform(wrist.X, wrist.Y));
        dc.PushTransform(new RotateTransform(angle));
        dc.PushTransform(new ScaleTransform(left ? -scale : scale, scale));
        dc.DrawGeometry(null, Outline, ArmDorsalHand);
        dc.Pop();
        dc.Pop();
        dc.Pop();
    }

    private static void DrawMouseReach(DrawingContext dc, double t)
    {
        double near = Ease(t, .08, .80);
        ArmKeyboard(dc, new Rect(32, 60, 98, 41));
        double x = Mix(198, 150, near);
        double y = Mix(68, 79, near);
        dc.DrawRoundedRectangle(Mist, Quiet, new Rect(x - 14, y - 17, 28, 42), 13, 13);
        dc.DrawLine(ArmKeyPen, P(x, y - 12), P(x, y - 5));
        var wrist = P(x - 10 + 6 * near, y + 33);
        double elbowX = Mix(152, 138, near);
        double elbowY = Mix(146, 151, near);
        dc.DrawGeometry(null, Fine, Shape(g =>
        {
            Begin(g, 112, 148); Cubic(g, 121, 149, elbowX - 5, elbowY + 6, elbowX, elbowY + 3);
            Cubic(g, elbowX + 11, elbowY, wrist.X + 5, wrist.Y + 4, wrist.X + 5, wrist.Y);
            Begin(g, 114, 136); Cubic(g, 124, 136, elbowX - 5, elbowY - 9, elbowX - 4, elbowY - 9);
            Line(g, wrist.X - 5, wrist.Y - 2);
        }));
        ArmSmallHand(dc, wrist, Mix(17, 7, near), .67, false);
        ArmArrow(dc, P(x + 10, y - 29), P(x - 3, y - 35), P(x - 20, y - 29));
    }

    private static void DrawKeyboardReach(DrawingContext dc, double t)
    {
        double near = Ease(t, .08, .82);
        double top = Mix(31, 63, near);
        ArmKeyboard(dc, new Rect(60, top, 120, 39));
        for (int side = 0; side < 2; side++)
        {
            bool left = side == 0;
            double sign = left ? -1 : 1;
            var wrist = P(120 + sign * 28, top + 52);
            double elbow = 120 + sign * Mix(54, 40, near);
            double elbowY = Mix(133, 145, near);
            dc.DrawGeometry(null, Fine, Shape(g =>
            {
                Begin(g, 120 + sign * 35, 153);
                Cubic(g, 120 + sign * 40, 154, elbow + sign * 7, elbowY + 5, elbow + sign * 6, elbowY);
                Cubic(g, elbow + sign * 5, elbowY - 11, wrist.X + sign * 7, wrist.Y + 6, wrist.X + sign * 5, wrist.Y);
                Begin(g, 120 + sign * 26, 148);
                Line(g, elbow - sign * 6, elbowY - 1);
                Line(g, wrist.X - sign * 4, wrist.Y);
            }));
            ArmSmallHand(dc, wrist, -sign * 9, .48, left);
        }
        ArmArrow(dc, P(196, top + 2), P(200, top + 14), P(196, top + 28));
    }
}
