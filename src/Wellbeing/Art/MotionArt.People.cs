using System.Windows;
using System.Windows.Media;

namespace Wellbeing.Art;

public static partial class MotionArt
{
    // Local origin is the head center. The small bridge, nose and chin read in profile at tray-overlay size.
    private static readonly Geometry Profile = Fixed("M -11,-2 C -13,-9 -8,-15 0,-15 C 8,-15 12,-11 12,-5 L 12,-2 15,2 Q 16,4 12,5 L 11,10 Q 10,13 6,13 L 2,13 Q -2,13 -5,9 C -9,6 -11,3 -11,-2 Z");
    private static readonly Geometry Chair = Fixed("M 66,78 L 71,105 Q 72,111 78,111 L 115,111 M 79,113 L 74,149 M 105,113 L 111,149");
    private static readonly Geometry Desk = Fixed("M 128,70 L 203,70 M 190,72 L 190,149");
    private static readonly Pen FootPen = Stroke(White, 7);
    private static readonly Pen BackLeg = Stroke(Soft, 8);

    private static void DrawPosture(DrawingContext dc, double t)
    {
        double lift = Ease(t, .12, .79);
        var hip = P(91, 101);
        var shoulder = P(Mix(104, 90, lift), Mix(70, 62, lift));
        var head = P(Mix(115, 93, lift), Mix(55, 43, lift));
        dc.DrawGeometry(null, Furniture, Chair);
        SideLeg(dc, hip, P(133, 101), P(132, 144), 0, false);
        Torso(dc, hip, shoulder, head, Mix(20, 0, lift));
        SideArm(dc, shoulder, P(Mix(110, 96, lift), 91), P(124, 95));
        double up = Mix(5, -3, lift);
        dc.DrawGeometry(null, Detail, Shape(g =>
        {
            Begin(g, 62, 73 + up);
            Cubic(g, 56, 67 + up, 55, 57 + up, 58, 47 + up);
            Begin(g, 52, 51 + up); Line(g, 58, 45 + up); Line(g, 62, 53 + up);
        }));
    }

    private static void DrawFeet(DrawingContext dc, double t)
    {
        double lower = Ease(t, .12, .83);
        dc.DrawGeometry(null, Furniture, Chair);
        dc.DrawGeometry(null, Furniture, Desk);
        var hip = P(91, 101);
        var shoulder = P(87, 64);
        var head = P(90, 45);
        // Each foot travels on two articulated links, with a small lead from the far leg.
        FootToFloor(dc, Offset(hip, -3, 1), Ease(t, .08, .71), true);
        FootToFloor(dc, hip, lower, false);
        Torso(dc, hip, shoulder, head, 2);
        SideArm(dc, shoulder, P(103, 73), P(130, 66));
        dc.PushOpacity(.35 + .65 * lower);
        dc.DrawLine(Detail, P(115, 153), P(159, 153));
        dc.Pop();
    }

    private static void FootToFloor(DrawingContext dc, Point hip, double amount, bool far)
    {
        double thigh = Mix(-38, far ? 11 : 3, amount) * Math.PI / 180;
        double shin = Mix(120, far ? 107 : 88, amount) * Math.PI / 180;
        var knee = Offset(hip, 41 * Math.Cos(thigh), 41 * Math.Sin(thigh));
        var ankle = Offset(knee, 40 * Math.Cos(shin), 40 * Math.Sin(shin));
        SideLeg(dc, hip, knee, ankle, Mix(-20, 0, amount), far);
    }

    private static void DrawStand(DrawingContext dc, double t)
    {
        double lean = Ease(t, .07, .32) - Ease(t, .34, .79);
        double rise = Ease(t, .19, .82);
        var ankle = P(126, 146);
        var hip = P(Mix(89, 125, rise), Mix(108, 75.5, rise));
        var shoulder = Offset(hip, Mix(2, 0, rise) + 17 * lean, -32 + 5 * lean);
        var head = Offset(shoulder, 2 + 5 * lean, -18 + 2 * lean);
        dc.PushTransform(new TranslateTransform(-1, 7));
        dc.DrawGeometry(null, Furniture, Chair);
        dc.Pop();
        var rearHip = Offset(hip, -3, 0);
        var rearAnkle = Offset(ankle, -11, 0);
        SideLeg(dc, rearHip, BendKnee(rearHip, rearAnkle, 36, 36), rearAnkle, -2, true);
        var knee = BendKnee(hip, ankle, 36, 35);
        SideLeg(dc, hip, knee, ankle, 0, false);
        Torso(dc, hip, shoulder, head, 12 * lean);
        var elbow = Offset(shoulder, 4 + 7 * lean, 21);
        SideArm(dc, shoulder, elbow, Offset(elbow, Mix(22, 6, rise) + 4 * lean, Mix(6, 20, rise)));
        dc.DrawLine(Detail, P(115, 155), P(154, 155));
    }

    private static Point BendKnee(Point hip, Point ankle, double thigh, double shin)
    {
        Vector axis = ankle - hip;
        double distance = axis.Length;
        axis /= distance;
        double along = (distance * distance + thigh * thigh - shin * shin) / (2 * distance);
        double outward = Math.Sqrt(Math.Max(0, thigh * thigh - along * along));
        return hip + axis * along + new Vector(axis.Y, -axis.X) * outward;
    }

    private static void Torso(DrawingContext dc, Point hip, Point shoulder, Point head, double tilt)
    {
        dc.DrawGeometry(White, null, Shape(g =>
        {
            Begin(g, hip.X - 8, hip.Y + 2, true);
            Cubic(g, hip.X - 12, hip.Y - 7, shoulder.X - 14, shoulder.Y + 12, shoulder.X - 9, shoulder.Y);
            Cubic(g, shoulder.X - 6, shoulder.Y - 8, shoulder.X + 4, shoulder.Y - 7, shoulder.X + 7, shoulder.Y + 1);
            Cubic(g, shoulder.X + 11, shoulder.Y + 12, hip.X + 6, hip.Y - 8, hip.X + 9, hip.Y + 1);
            Cubic(g, hip.X + 10, hip.Y + 7, hip.X - 5, hip.Y + 10, hip.X - 8, hip.Y + 2);
        }));
        dc.DrawLine(Limb, Offset(shoulder, 0, -1), Offset(head, -1, 8));
        dc.PushTransform(new TranslateTransform(head.X, head.Y));
        dc.PushTransform(new RotateTransform(tilt));
        dc.DrawGeometry(White, null, Profile);
        dc.Pop();
        dc.Pop();
    }

    private static void SideArm(DrawingContext dc, Point shoulder, Point elbow, Point wrist)
    {
        dc.DrawGeometry(null, Limb, Shape(g =>
        {
            g.BeginFigure(Offset(shoulder, 2, 0), false, false);
            g.LineTo(elbow, true, true);
            g.LineTo(wrist, true, true);
        }));
    }

    private static void SideLeg(DrawingContext dc, Point hip, Point knee, Point ankle, double toeAngle, bool far)
    {
        dc.DrawGeometry(null, far ? BackLeg : Leg, Shape(g =>
        {
            g.BeginFigure(hip, false, false);
            g.LineTo(knee, true, true);
            g.LineTo(ankle, true, true);
        }));
        dc.PushTransform(new RotateTransform(toeAngle, ankle.X, ankle.Y));
        dc.DrawLine(far ? BackLeg : FootPen, Offset(ankle, -1, 1), Offset(ankle, 14, 2));
        dc.Pop();
    }

    private static void DrawShoulders(DrawingContext dc, double t)
    {
        double down = Ease(t, .12, .81);
        double shoulder = Mix(72, 93, down);
        double spread = Mix(0, 6, down);
        double head = Mix(0, -2, down);
        dc.PushTransform(new TranslateTransform(0, head));
        var face = Shape(g =>
        {
            Begin(g, 103, 54, true);
            Cubic(g, 100, 38, 107, 28, 120, 28);
            Cubic(g, 134, 28, 140, 39, 137, 54);
            Cubic(g, 135, 68, 127, 76, 120, 76);
            Cubic(g, 111, 76, 105, 66, 103, 54);
        });
        dc.DrawGeometry(Mist, Outline, face);
        Curve(dc, Quiet, P(104, 50), P(111, 49), P(117, 46), P(121, 41));
        dc.Pop();
        dc.DrawGeometry(Mist, Outline, Shape(g =>
        {
            Begin(g, 74 - spread, 137);
            Cubic(g, 75 - spread, 124, 76 - spread, shoulder + 8, 85 - spread, shoulder + 2);
            Cubic(g, 94 - spread, shoulder - 5, 104, shoulder + 6, 110, 84);
            Cubic(g, 111, 81, 111, 76, 111, 72 + head);
            Begin(g, 129, 72 + head);
            Cubic(g, 129, 76, 129, 81, 130, 84);
            Cubic(g, 136, shoulder + 6, 146 + spread, shoulder - 5, 155 + spread, shoulder + 2);
            Cubic(g, 164 + spread, shoulder + 8, 165 + spread, 124, 166 + spread, 137);
        }));
        Curve(dc, Fine, P(102, 89 + 3 * down), P(107, 108 + 2 * down), P(132, 108 + 2 * down), P(138, 89 + 3 * down));
        for (int sign = -1; sign <= 1; sign += 2)
        {
            double x = 120 + 68 * sign;
            double y = shoulder - 11;
            dc.DrawGeometry(null, Detail, Shape(g =>
            {
                Begin(g, x - 8 * sign, y - 13);
                Cubic(g, x - 3 * sign, y - 10, x, y - 4, x, y + 3);
                Begin(g, x - 5, y - 2); Line(g, x, y + 4); Line(g, x + 5, y - 2);
            }));
        }
    }
}
