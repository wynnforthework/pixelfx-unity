using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 shadow/grasping-hands.js and shadow/_lib.js. See NOTICE.txt.
    internal sealed partial class GraspingHandsEffect
    {
        private struct Arm
        {
            internal double X, Y, Length, Width, Lean, Bend, Curve, Side, Start, Retract, Phase;
            internal double SnapX, SnapY, SnapTime;
            internal bool Up, Closed, Down;
        }

        private struct Section
        {
            internal double X, Y, Angle, Dx, Dy, Width;
        }

        private static readonly double[] FingerOffsets = { -2.2, -0.75, 0.75, 2.2 };
        private readonly Arm[] arms = new Arm[4];
        // A cross section every half pixel, including both endpoints of the longest arm.
        private readonly Section[] spine = new Section[105];

        private Arm CreateArm(double x, double y, int side, int riseOrder, int fallOrder) => new Arm
        {
            X = x + random.Range(-3, 3), Y = y,
            Length = y < 0 ? random.Range(44, 52) : random.Range(36, 44),
            Width = y < 0 ? random.Range(3.2, 3.8) : random.Range(3.6, 4.2),
            Lean = -side * random.Range(0.16, 0.3), Bend = side * random.Range(0.35, 0.6),
            Curve = side * random.Range(0.05, 0.15), Side = side,
            Start = 0.3 + riseOrder * 0.06 + random.Range(0, 0.03),
            Retract = 1.45 + fallOrder * 0.09 + random.Range(0, 0.05),
            Phase = random.Range(0, Tau)
        };

        private static double OutBack(double t, double overshoot) => t <= 0 ? 0 : t >= 1 ? 1 :
            1 + (overshoot + 1) * Pow(t - 1, 3) + overshoot * Square(t - 1);

        private int Pose(in Arm arm, out double grip)
        {
            grip = 0;
            double e = Clamp((time - arm.Start) / 0.22), d = Clamp((time - arm.Retract) / 0.34);
            if (e <= 0 || d >= 1) return 0;
            double rise = OutBack(e, 1.6) * (1 - d * d), hidden = (1 - rise) * arm.Length;
            double shut = OutBack((time - arm.Start - 0.3) / 0.12, 2.2);
            double splay = Clamp((time - arm.Retract) / (arm.Retract + 0.12 - arm.Retract));
            splay = splay * splay * (3 - 2 * splay);
            grip = shut * (1 - splay) - 0.35 * splay;
            double strain = time > arm.Start + 0.5 && time < arm.Retract ? Sin(time * 47 + arm.Phase) * 0.03 : 0;
            double elbow = arm.Bend * (0.3 + 0.7 * grip) * (1 - d) + strain;
            double lean = arm.Lean + 0.06 * Sin(time * 2.2 + arm.Phase) + d * arm.Lean * 0.6;
            double angle = -PI / 2 + lean;
            double x = arm.X - Cos(angle) * hidden, y = arm.Y - Sin(angle) * hidden;
            int count = (int)Ceiling(arm.Length / 0.5) + 1;
            for (int i = 0; i < count; i++)
            {
                double u = i * 0.5 / arm.Length;
                spine[i] = new Section
                {
                    X = x, Y = y, Angle = angle, Dx = Cos(angle), Dy = Sin(angle),
                    Width = arm.Width * (1 - 0.5 * u) + 0.4
                };
                // Concentrate the bend at the elbow and taper toward the wrist.
                angle += 0.5 * (elbow * Exp(-Square((u - 0.52) / 0.07)) / (0.07 * Sqrt(PI) * arm.Length)
                    + arm.Curve / arm.Length);
                x += Cos(angle) * 0.5;
                y += Sin(angle) * 0.5;
            }
            return count;
        }

        private void DrawArms(bool back, uint[] palette)
        {
            foreach (var arm in arms)
            {
                if ((arm.Y < 0) != back) continue;
                int count = Pose(arm, out double grip);
                if (count == 0) continue;
                DrawArm(count, arm.Y, palette);
                var tip = spine[count - 1];
                if (tip.Y <= arm.Y - 2) DrawHand(tip, arm.Side, grip, palette);
            }
        }

        private void DrawArm(int count, double surface, uint[] palette)
        {
            int first = -1;
            for (int i = 0; i < count; i++)
            {
                ref readonly var q = ref spine[i];
                if (q.Y > surface) continue;
                if (first < 0) first = i;
                double nx = -q.Dy, ny = q.Dx, side = nx * -0.6 + ny * -0.8 >= 0 ? 1 : -1;
                for (double v = -q.Width; v <= q.Width; v += 0.5)
                {
                    double y = q.Y + ny * v, u = v / q.Width * side;
                    if (y <= surface) painter.Dot(q.X + nx * v, y, palette[u > 0.55 ? 2 : u > -0.45 ? 1 : 0]);
                }
            }
            if (first < 0) return;
            for (int i = first; i < count; i++)
            {
                ref readonly var q = ref spine[i];
                if (q.Y > surface) continue;
                double nx = -q.Dy, ny = q.Dx, light = nx * -0.6 + ny * -0.8;
                double w = light >= 0 ? q.Width : -q.Width;
                if (q.Y - ny * w <= surface) painter.Dot(q.X - nx * w, q.Y - ny * w, palette[3]);
                if (q.Y + ny * w <= surface)
                    painter.Dot(q.X + nx * w, q.Y + ny * w, palette[Abs(light) > 0.8 ? 7 : 6]);
            }
            var root = spine[first];
            painter.Line(root.X - root.Width - 1.5, surface, root.X + root.Width + 1.5, surface, palette[5]);
        }

        private void DrawHand(Section tip, double side, double grip, uint[] palette)
        {
            double dx = tip.Dx, dy = tip.Dy, nx = -dy, ny = dx;
            double cx = tip.X + dx * 2.6, cy = tip.Y + dy * 2.6;
            painter.Shade(cx - 5, cy - 5, cx + 5, cy + 5, (cx, cy, dx, dy, nx, ny, side, palette),
                static (x, y, s) =>
                {
                    double a = (x - s.cx) * s.dx + (y - s.cy) * s.dy;
                    double b = (x - s.cx) * s.nx + (y - s.cy) * s.ny;
                    double d = Square(a / 3) + Square(b / 2.7);
                    if (d > 1.25) return default;
                    int index = d > 1 ? (b * s.side < 0 ? 6 : 3) : (b * s.side < -1 ? 2 : 1);
                    return (s.palette[index], 1.0);
                });

            double spread = 1 - 0.65 * Max(0, grip), curl = grip * 1.2;
            for (int i = 0; i < FingerOffsets.Length; i++)
            {
                double offset = FingerOffsets[i], angle = tip.Angle + offset * 0.2 * spread;
                double x = cx + dx * 2.6 + nx * offset * 0.9, y = cy + dy * 2.6 + ny * offset * 0.9;
                double length = i == 0 || i == 3 ? 2.6 : 3.2;
                var joint = Bone(x, y, angle + curl * side * 0.6, length, false);
                Bone(joint.X, joint.Y, angle + curl * side * 1.5, length * 0.85, true);
            }
            var thumb = Bone(cx - nx * side * 2.4, cy - ny * side * 2.4, tip.Angle - side * (1 - 0.6 * grip), 2.4, false);
            Bone(thumb.X, thumb.Y, tip.Angle - side * (0.6 - 1.4 * grip), 2, true);
            painter.Glow(cx, cy, 8, palette[5], 0.18 + 0.3 * Max(0, grip));

            (double X, double Y) Bone(double x, double y, double angle, double length, bool last)
            {
                double c = Cos(angle), s = Sin(angle), endX = x + c * length, endY = y + s * length;
                int ox = Round(s * side), oy = Round(-c * side);
                painter.Line(x, y, endX, endY, palette[1]);
                painter.Line(x + ox, y + oy, endX + ox, endY + oy, palette[5]);
                if (last)
                {
                    painter.Dot(endX, endY, White);
                    painter.Dot(endX + c, endY + s, palette[7]);
                }
                return (endX, endY);
            }
        }
    }
}
