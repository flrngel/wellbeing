using System.Windows;
using System.Windows.Media;

namespace Wellbeing.Art;

public static partial class MotionArt
{
    private static readonly Pen LowerSeat = Stroke(Soft, 5);
    private static readonly Pen LowerFrontLeg = Stroke(White, 11);
    private static readonly Pen LowerRearArm = Stroke(Soft, 6);
    private static readonly Pen LowerTick = Stroke(Mint, 2.4);

    private static void LowerChair(DrawingContext dc, double seatY, double edge)
    {
        dc.DrawGeometry(null, Furniture, Shape(g =>
        {
            Begin(g, 69, seatY - 39);
            Cubic(g, 69, seatY - 30, 73, seatY - 13, 74, seatY - 6);
            Cubic(g, 75, seatY - 1, 77, seatY, 82, seatY);
            Line(g, edge, seatY);
            Begin(g, 95, seatY + 2); Line(g, 95, 142);
            Begin(g, 75, 149); Line(g, 95, 141); Line(g, 115, 149);
        }));
        dc.DrawLine(LowerSeat, P(80, seatY), P(edge, seatY));
    }

    private static void LowerRestingTorso(DrawingContext dc, Point hip, double lean)
    {
        var shoulder = Offset(hip, lean, -38);
        Torso(dc, hip, shoulder, Offset(shoulder, 1 + lean * .16, -19), lean * .55);
        SideArm(dc, shoulder, Offset(shoulder, 3, 23), Offset(hip, 25, -3));
    }

    private static void LowerArrow(DrawingContext dc, Point from, Point to)
    {
        Vector direction = to - from;
        direction.Normalize();
        var across = new Vector(-direction.Y, direction.X);
        Point basePoint = to - direction * 6;
        dc.DrawLine(Detail, from, to);
        dc.DrawLine(Detail, basePoint + across * 4, to);
        dc.DrawLine(Detail, to, basePoint - across * 4);
    }

    private static void DrawSlideBack(DrawingContext dc, double t)
    {
        double slide = Ease(t, .10, .77);
        double brace = Math.Sin(Math.PI * slide);
        var hip = P(Mix(116, 87, slide), 104 - 3 * brace);
        LowerChair(dc, 114, 121);
        // The feet brace during the scoot, then shuffle back beneath the knees.
        var ankle = P(Mix(151, 127, Ease(t, .36, .83)), 147);
        SideLeg(dc, hip, BendKnee(hip, ankle, 41, 43), ankle, 0, false);
        LowerRestingTorso(dc, hip, Mix(8, -4, slide) + 6 * brace);
        LowerArrow(dc, P(116, 126), P(100, 126));
    }

    private static void DrawLumbar(DrawingContext dc, double t)
    {
        double place = Ease(t, .12, .66);
        double settle = Ease(t, .32, .82);
        var hip = P(92, 104);
        var shoulder = P(Mix(103, 87, settle), 67);
        LowerChair(dc, 114, 118);
        SideLeg(dc, hip, P(134, 104), P(132, 147), 0, false);
        // A rolled pad travels down the front of the backrest into the lumbar curve.
        double x = Mix(69, 77, place);
        double y = Mix(59, 91, place);
        dc.PushTransform(new RotateTransform(-13, x, y));
        dc.DrawRoundedRectangle(Mint, null, new Rect(x - 6, y - 12, 12, 24), 5, 5);
        dc.Pop();
        Torso(dc, hip, shoulder, Offset(shoulder, 2, -19), Mix(8, 1, settle));
        SideArm(dc, shoulder, Offset(shoulder, 5, 23), Offset(hip, 26, -4));
        LowerArrow(dc, P(46, 88), P(62, 90));
    }

    private static void LowerFrontSeat(DrawingContext dc)
    {
        dc.DrawGeometry(null, Furniture, Shape(g =>
        {
            Begin(g, 94, 77); Line(g, 94, 108); Line(g, 146, 108); Line(g, 146, 77);
            Begin(g, 97, 112); Line(g, 94, 147);
            Begin(g, 143, 112); Line(g, 146, 147);
        }));
        dc.DrawLine(LowerSeat, P(91, 111), P(149, 111));
        dc.DrawGeometry(Mist, Outline, Shape(g =>
        {
            Begin(g, 105, 68, true);
            Cubic(g, 107, 64, 113, 65, 115, 61);
            Line(g, 115, 56); Line(g, 125, 56); Line(g, 125, 61);
            Cubic(g, 127, 66, 133, 64, 136, 68);
            Cubic(g, 141, 75, 133, 91, 134, 103);
            Cubic(g, 131, 109, 109, 109, 106, 103);
            Cubic(g, 107, 90, 101, 75, 105, 68);
        }));
        dc.DrawGeometry(White, null, Shape(g =>
        {
            Begin(g, 108, 44, true);
            Cubic(g, 107, 25, 133, 25, 132, 44);
            Cubic(g, 132, 53, 127, 60, 120, 60);
            Cubic(g, 113, 60, 108, 53, 108, 44);
        }));
        foreach (int side in new[] { -1, 1 })
        {
            var shoulder = P(120 + 14 * side, 71);
            Curve(dc, Limb, shoulder, Offset(shoulder, 3 * side, 10),
                P(120 + 22 * side, 95), P(120 + 16 * side, 101));
        }
    }

    private static void LowerFrontLimb(DrawingContext dc, Point hip, Point knee, Point ankle, Point toe, bool far)
    {
        Pen limb = far ? BackLeg : LowerFrontLeg;
        dc.DrawLine(limb, hip, knee);
        dc.DrawLine(limb, knee, ankle);
        dc.DrawLine(far ? BackLeg : FootPen, ankle, toe);
    }

    private static void DrawUncrossLegs(DrawingContext dc, double t)
    {
        double open = Ease(t, .13, .78);
        double lift = Math.Sin(open * Math.PI);
        LowerFrontSeat(dc);
        LowerFrontLimb(dc, P(111, 101), P(106, 111), P(105, 147), P(100, 150), true);
        var knee = P(Mix(103, 135, open), Mix(110, 112, open) - 7 * lift);
        var ankle = P(Mix(85, 136, open), Mix(141, 147, open) - 11 * lift);
        LowerFrontLimb(dc, P(130, 98), knee, ankle, Offset(ankle, Mix(-5, 5, open), 3), false);
        LowerArrow(dc, P(151, 118), P(167, 118));
    }

    private static void DrawUntuckFoot(DrawingContext dc, double t)
    {
        double release = Ease(t, .10, .73);
        double drop = Ease(t, .29, .82);
        LowerFrontSeat(dc);
        var knee = P(Mix(91, 105, drop), Mix(113, 111, drop));
        var ankle = P(Mix(122, 104, release) - 9 * Math.Sin(Math.PI * release),
                      Mix(102, 147, drop) + 6 * (release - drop));
        LowerFrontLimb(dc, P(110, 99), knee, ankle,
            Offset(ankle, Mix(10, -6, release), Mix(-2, 3, release)), false);
        LowerFrontLimb(dc, P(131, 100), P(135, 109), P(137, 147), P(142, 150), true);
        LowerArrow(dc, P(79, 119), P(79, 136));
    }

    private static void DrawKneeSpace(DrawingContext dc, double t)
    {
        double shorten = Ease(t, .13, .78);
        double edge = Mix(134, 116, shorten);
        var hip = P(93, 104);
        LowerChair(dc, 114, edge);
        SideLeg(dc, hip, P(137, 105), P(136, 147), 0, false);
        LowerRestingTorso(dc, hip, -2);
        // Dimension lines follow the seat edge and the back of the calf.
        dc.DrawLine(LowerTick, P(edge, 118), P(edge, 129));
        dc.DrawLine(LowerTick, P(131, 118), P(131, 129));
        dc.DrawLine(LowerTick, P(edge, 124), P(131, 124));
    }

    private static void DrawSeatHeight(DrawingContext dc, double t)
    {
        double raise = Ease(t, .12, .79);
        var hip = P(92, Mix(122, 104, raise));
        var ankle = P(133, 147);
        LowerChair(dc, hip.Y + 10, 117);
        SideLeg(dc, hip, BendKnee(hip, ankle, 41, 43), ankle, 0, false);
        LowerRestingTorso(dc, hip, -3);
        LowerArrow(dc, P(54, 127), P(54, 107));
        dc.PushOpacity(raise);
        dc.DrawLine(LowerTick, P(145, 104), P(164, 104));
        dc.Pop();
    }

    private static void DrawAnklePumps(DrawingContext dc, double t)
    {
        double toes = Ease(t, .04, .24) - Ease(t, .32, .51);
        double heel = Ease(t, .39, .65) - Ease(t, .72, .9);
        double angle = (-34 * toes + 34 * heel) * Math.PI / 180;
        // Roll around the heel during toe lift and the ball during heel lift.
        var ankle = P(134 + 15 * (1 - Math.Cos(angle)) * heel, 146 - 15 * Math.Max(0, Math.Sin(angle)));
        var hip = P(92, 104);
        LowerChair(dc, 114, 118);
        SideLeg(dc, hip, P(122, 106), P(115, 145), 0, true);
        SideLeg(dc, hip, BendKnee(hip, ankle, 42, 42), ankle, angle * 180 / Math.PI, false);
        LowerRestingTorso(dc, hip, -2);
        dc.DrawLine(LowerTick, P(126, 153), P(155, 153));
        Curve(dc, Detail, P(158, 147), P(163, 144), P(164, 137), P(162, 132));
        dc.DrawLine(Detail, P(162, 132), P(159, 137));
        dc.DrawLine(Detail, P(162, 132), P(167, 135));
    }

    private static Point LowerSteppingAnkle(double steps, bool alternate)
    {
        double x = alternate ? 115 : 104;
        for (int step = alternate ? 1 : 0; step < 4; step += 2)
        {
            double phase = Math.Clamp(steps - step, 0, 1);
            x += (step == 3 ? 26 : 39) * Ease(phase, 0, 1);
            if (phase > 0 && phase < 1)
                return P(x, 147 - 10 * Math.Sin(Math.PI * phase));
        }
        return P(x, 147);
    }

    private static void DrawWalk(DrawingContext dc, double t)
    {
        double rise = Ease(t, .055, .34);
        double lean = Ease(t, .015, .15) - Ease(t, .16, .34);
        double steps = Math.Clamp((t - .32) / .62, 0, 1) * 4;
        var front = LowerSteppingAnkle(steps, false);
        var rear = LowerSteppingAnkle(steps, true);
        double walking = Ease(t, .32, .43) - Ease(t, .83, .94);
        double swing = Math.Sin(Math.PI * steps) * walking;
        var hip = P(Mix(78, (front.X + rear.X) * .5, rise),
                    Mix(107, 78, rise) - 1.7 * Math.Sin(Math.PI * steps) * Math.Sin(Math.PI * steps));
        var shoulder = Offset(hip, 1 + 16 * lean + 2 * walking, -35 + 5 * lean);
        var head = Offset(shoulder, 2 + 4 * lean, -18);
        dc.PushTransform(new TranslateTransform(-15, 3));
        LowerChair(dc, 113, 114);
        dc.Pop();
        SideLeg(dc, Offset(hip, -2, 0), BendKnee(Offset(hip, -2, 0), rear, 36, 36), rear, -8 * Math.Max(0, -swing), true);
        SideLeg(dc, hip, BendKnee(hip, front, 36, 36), front, -8 * Math.Max(0, swing), false);
        var rearElbow = Offset(shoulder, -2 + 8 * swing, 20);
        dc.DrawLine(LowerRearArm, shoulder, rearElbow);
        dc.DrawLine(LowerRearArm, rearElbow, Offset(rearElbow, 5 + 6 * swing, 16));
        Torso(dc, hip, shoulder, head, 13 * lean);
        var elbow = Offset(shoulder, 4 - 10 * swing, 21);
        SideArm(dc, shoulder, elbow, Offset(elbow, Mix(18, 6, rise) - 8 * swing, Mix(8, 17, rise)));
        LowerArrow(dc, P(152, 157), P(174, 157));
    }
}
