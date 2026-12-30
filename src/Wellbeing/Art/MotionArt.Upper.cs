using System.Windows;
using System.Windows.Media;

namespace Wellbeing.Art;

public static partial class MotionArt
{
    // The profile origin sits just below the ear, so nodding rotates the chin around the neck.
    private static readonly Geometry UpperProfile = Fixed(
        "M -12,2 C -20,-5 -22,-16 -19,-26 C -16,-38 -2,-43 10,-37 " +
        "C 17,-34 20,-28 20,-21 L 20,-17 25,-10 Q 26,-8 21,-7 " +
        "L 20,-2 Q 20,5 15,6 L 7,6 Q 1,5 -2,2");
    private static readonly Geometry UpperProfileHair = Fixed(
        "M -17,-16 Q -8,-18 -4,-27 Q 7,-26 15,-31 M -9,-12 Q -4,-16 -3,-10 Q -3,-6 -6,-6");
    private static readonly Geometry UpperFrontFace = Fixed(
        "M -18,-3 C -21,-17 -13,-28 0,-28 C 14,-28 21,-18 18,-3 " +
        "Q 23,-6 20,2 Q 19,6 16,6 C 14,16 6,23 0,23 C -6,23 -14,16 -16,6 Q -21,6 -21,0 Q -21,-5 -18,-3 Z");
    private static readonly Geometry UpperFringe = Fixed(
        "M -17,-8 Q -7,-9 -1,-19 Q 4,-13 16,-12");
    private static readonly Geometry UpperPalm = Fixed(
        "M -6,1 Q -7,-4 -5,-6 Q -4,-9 -1,-7 Q 1,-10 4,-8 Q 7,-8 8,-3 L 8,2 Q 7,8 2,9 Q -3,9 -6,5 Z");
    private static readonly Pen UpperSeam = Stroke(Soft, 2.2);
    private static readonly Pen UpperSleeve = Stroke(White, 12);
    private static readonly Pen UpperForearm = Stroke(White, 8);

    private static Point UpperRotated(Point origin, double x, double y, double angle)
    {
        double a = angle * Math.PI / 180;
        return Offset(origin, x * Math.Cos(a) - y * Math.Sin(a), x * Math.Sin(a) + y * Math.Cos(a));
    }

    private static void UpperArrow(DrawingContext dc, Point start, Point control1, Point control2, Point tip)
    {
        Curve(dc, Detail, start, control1, control2, tip);
        Vector direction = tip - control2;
        direction.Normalize();
        var wing = new Vector(-direction.Y, direction.X) * 5;
        dc.DrawLine(Detail, tip, tip - direction * 7 + wing);
        dc.DrawLine(Detail, tip, tip - direction * 7 - wing);
    }

    private static void UpperSideBust(DrawingContext dc, Point head, double angle, double shoulderX)
    {
        Point nape = UpperRotated(head, -12, 2, angle);
        Point throat = UpperRotated(head, 7, 6, angle);
        dc.DrawGeometry(Mist, Outline, Shape(g =>
        {
            g.BeginFigure(nape, false, false);
            Cubic(g, nape.X + 1, nape.Y + 12, shoulderX + 1, 96, shoulderX - 8, 103);
            Cubic(g, shoulderX - 23, 113, shoulderX - 21, 132, shoulderX - 20, 146);
            Begin(g, shoulderX + 27, 146);
            Cubic(g, shoulderX + 31, 128, shoulderX + 30, 115, shoulderX + 20, 104);
            Cubic(g, shoulderX + 12, 94, throat.X - 3, throat.Y + 12, throat.X, throat.Y);
        }));
        Curve(dc, Quiet, P(shoulderX - 10, 106), P(shoulderX + 1, 105), P(shoulderX + 6, 111), P(shoulderX + 8, 116));
        dc.PushTransform(new TranslateTransform(head.X, head.Y));
        dc.PushTransform(new RotateTransform(angle));
        dc.DrawGeometry(Mist, Outline, UpperProfile);
        dc.DrawGeometry(null, UpperSeam, UpperProfileHair);
        dc.DrawEllipse(White, null, P(15.5, -18), 1.5, 1.5);
        dc.Pop();
        dc.Pop();
    }

    private static void UpperFrontHead(DrawingContext dc, Point center, double angle)
    {
        dc.PushTransform(new TranslateTransform(center.X, center.Y));
        dc.PushTransform(new RotateTransform(angle));
        dc.DrawGeometry(Mist, Outline, UpperFrontFace);
        dc.DrawGeometry(null, Quiet, UpperFringe);
        dc.Pop();
        dc.Pop();
    }

    private static void UpperFrontShirt(DrawingContext dc, Point head, double angle, double leftY, double rightY)
    {
        var left = UpperRotated(head, -10, 18, angle);
        var right = UpperRotated(head, 10, 18, angle);
        dc.DrawGeometry(Mist, Outline, Shape(g =>
        {
            Begin(g, 68, 145);
            Cubic(g, 70, 125, 66, leftY + 5, 83, leftY);
            Cubic(g, 94, leftY - 3, left.X + 2, left.Y + 11, left.X, left.Y);
            Begin(g, right.X, right.Y);
            Cubic(g, right.X - 1, right.Y + 13, 149, rightY - 3, 157, rightY);
            Cubic(g, 172, rightY + 2, 171, 124, 173, 145);
        }));
        Curve(dc, Quiet, P(96, leftY - 3), P(104, leftY + 14), P(136, rightY + 14), P(144, rightY - 3));
    }

    private static void DrawHeadBack(DrawingContext dc, double t)
    {
        double retract = Ease(t, .1, .8);
        UpperSideBust(dc, P(Mix(141, 113, retract), Mix(79, 71, retract)), Mix(8, 0, retract), 108);
        UpperArrow(dc, P(85, 58), P(76, 58), P(65, 58), P(53, 58));
        dc.PushOpacity(.25 + .6 * retract);
        dc.DrawEllipse(Mint, null, P(106, 112), 3, 3);
        dc.Pop();
    }

    private static void DrawLevelChin(DrawingContext dc, double t)
    {
        double nod = Ease(t, .12, .78);
        UpperSideBust(dc, P(115, 77), Mix(-36, 0, nod), 108);
        UpperArrow(dc, P(155, 41), P(167, 48), P(171, 61), P(168, 73));
        dc.PushOpacity(nod);
        dc.DrawLine(Detail, P(147, 83), P(169, 83));
        dc.Pop();
    }

    private static void DrawHeadTilt(DrawingContext dc, double t)
    {
        double center = Ease(t, .1, .8);
        var face = P(Mix(103, 120, center), Mix(62, 58, center));
        double angle = Mix(-34, 0, center);
        UpperFrontShirt(dc, face, angle, 100, 100);
        UpperFrontHead(dc, face, angle);
        UpperArrow(dc, P(133, 24), P(147, 25), P(158, 32), P(160, 43));
    }

    private static void UpperArmAndHand(DrawingContext dc, Point shoulder, Point elbow, Point hand)
    {
        dc.DrawLine(UpperSleeve, shoulder, elbow);
        dc.DrawLine(UpperForearm, elbow, hand);
        dc.PushTransform(new TranslateTransform(hand.X, hand.Y));
        dc.DrawGeometry(White, null, UpperPalm);
        dc.Pop();
    }

    private static void DrawChinRest(DrawingContext dc, double t)
    {
        double release = Ease(t, .1, .8);
        var face = P(Mix(129, 116, release), Mix(72, 55, release));
        double angle = Mix(13, 0, release);
        UpperFrontShirt(dc, face, angle, 109, 105);
        UpperFrontHead(dc, face, angle);
        dc.DrawLine(Furniture, P(54, 150), P(197, 150));
        UpperArmAndHand(dc, P(154, 109), P(Mix(168, 155, release), 142),
            P(Mix(137, 185, release), Mix(92, 141, release)));
        UpperArrow(dc, P(179, 92), P(185, 97), P(189, 107), P(188, 118));
    }

    private static void UpperPhone(DrawingContext dc, Point center, double angle)
    {
        dc.PushTransform(new TranslateTransform(center.X, center.Y));
        dc.PushTransform(new RotateTransform(angle));
        dc.DrawRoundedRectangle(null, Detail, new Rect(-7, -18, 14, 36), 3, 3);
        dc.DrawLine(Detail, P(-2, 12), P(2, 12));
        dc.Pop();
        dc.Pop();
    }

    private static void DrawPhoneShoulder(DrawingContext dc, double t)
    {
        double release = Ease(t, .14, .81);
        var face = P(Mix(129, 117, release), Mix(65, 58, release));
        double angle = Mix(28, 0, release);
        UpperFrontShirt(dc, face, angle, 104, Mix(83, 105, release));
        UpperFrontHead(dc, face, angle);
        var phone = P(Mix(153, 146, release), Mix(70, 58, release));
        // The hand arrives before the shoulder drops and supports the receiver at the ear.
        double grasp = Ease(t, .03, .53);
        UpperArmAndHand(dc, P(157, Mix(86, 109, release)), P(Mix(171, 177, grasp), Mix(135, 114, grasp)),
            P(Mix(180, phone.X + 8, grasp), Mix(141, phone.Y + 10, grasp)));
        UpperPhone(dc, phone, Mix(27, 2, release));
        UpperArrow(dc, P(183, 68), P(189, 74), P(190, 84), P(188, 92));
    }

    private static void DrawPhoneLift(DrawingContext dc, double t)
    {
        double lift = Ease(t, .1, .81);
        var head = P(Mix(116, 103, lift), Mix(74, 69, lift));
        UpperSideBust(dc, head, Mix(32, 0, lift), 97);
        var phone = P(Mix(147, 163, lift), Mix(123, 64, lift));
        UpperArmAndHand(dc, P(98, 111), P(Mix(111, 126, lift), Mix(147, 120, lift)), Offset(phone, -5, 12));
        UpperPhone(dc, phone, Mix(27, 8, lift));
        UpperArrow(dc, P(171, 120), P(181, 113), P(185, 102), P(185, 91));
    }

    private static void DrawSideLean(DrawingContext dc, double t)
    {
        double balance = Ease(t, .1, .8);
        // The pelvis stays on the seat while the ribcage rotates over it.
        dc.DrawGeometry(null, Furniture, FixedUpperSeat);
        dc.PushTransform(new RotateTransform(Mix(-21, 0, balance), 120, 136));
        dc.DrawGeometry(null, Outline, FixedUpperSeatedBody);
        UpperFrontHead(dc, P(120, 55), 0);
        dc.DrawLine(Quiet, P(94, 106), P(98, 127));
        dc.DrawLine(Quiet, P(146, 106), P(142, 127));
        dc.Pop();
        UpperArrow(dc, P(151, 46), P(161, 47), P(170, 54), P(174, 61));
    }

    private static readonly Geometry FixedUpperSeat = Fixed(
        "M 72,113 L 72,137 Q 72,144 82,144 L 157,144 Q 166,144 166,136 L 166,113 " +
        "M 86,145 L 84,155 M 153,145 L 155,155");
    private static readonly Geometry FixedUpperSeatedBody = Fixed(
        "M 111,73 Q 112,82 105,85 L 93,89 Q 85,91 84,102 L 82,126 Q 82,131 87,132 " +
        "M 129,73 Q 128,82 135,85 L 147,89 Q 155,91 156,102 L 158,126 Q 158,131 153,132 " +
        "M 98,104 Q 100,119 97,134 Q 119,140 143,134 Q 140,119 142,104");

    private static readonly Geometry UpperOverheadSeat = Fixed(
        "M -35,-2 Q -44,13 -37,27 Q -32,36 0,37 Q 32,36 37,27 Q 44,13 35,-2 " +
        "M -41,-1 L -43,15 M 41,-1 L 43,15");
    private static readonly Geometry UpperOverheadHair = Fixed(
        "M -12,3 C -14,-9 -8,-16 0,-16 C 9,-16 15,-8 13,3 C 12,14 7,18 0,18 C -8,17 -12,12 -12,3 Z");

    private static void DrawTorsoTwist(DrawingContext dc, double t)
    {
        double swivel = Ease(t, .09, .8);
        dc.DrawGeometry(null, Furniture, FixedUpperWorktop);
        dc.PushTransform(new TranslateTransform(119, 109));
        dc.PushTransform(new RotateTransform(Mix(-59, 0, swivel)));
        dc.DrawGeometry(null, Furniture, UpperOverheadSeat);
        dc.Pop();
        dc.PushTransform(new RotateTransform(Mix(-24, 0, swivel)));
        dc.DrawGeometry(Mist, Outline, FixedUpperShoulders);
        dc.DrawGeometry(null, Outline, FixedUpperForearms);
        dc.DrawEllipse(White, null, P(0, -18), 3.3, 4.5);
        dc.DrawGeometry(White, null, UpperOverheadHair);
        dc.Pop();
        dc.Pop();
        UpperArrow(dc, P(63, 124), P(57, 111), P(59, 97), P(69, 86));
    }

    private static readonly Geometry FixedUpperWorktop = Fixed(
        "M 57,53 L 182,53 M 94,31 Q 119,29 144,31 L 144,36 Q 119,34 94,36 Z M 119,36 L 119,41 M 111,42 L 127,42");
    private static readonly Geometry FixedUpperShoulders = Fixed(
        "M -29,-2 Q -31,-10 -22,-12 Q -14,-12 -9,-8 Q 0,-3 9,-8 " +
        "Q 14,-12 22,-12 Q 31,-10 29,-2 Q 28,11 12,14 Q 0,17 -12,14 Q -28,11 -29,-2 Z");
    private static readonly Geometry FixedUpperForearms = Fixed(
        "M -28,-3 Q -36,-7 -33,-17 L -25,-36 Q -23,-39 -20,-39 " +
        "M 28,-3 Q 36,-7 33,-17 L 25,-36 Q 23,-39 20,-39");
}
