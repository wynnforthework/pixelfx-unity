using static System.Math;

namespace PixelFx
{
    // Patch PixelFX 5294518 core/particles.js and critters/_lib.js. See NOTICE.txt.
    internal static class CritterMotion
    {
        internal static (double x, double y) Fly(double x, double y, double vx, double vy, double age,
            double gravity, double drag)
        {
            if (drag <= 0) return (x + vx * age, y + vy * age + 0.5 * gravity * age * age);
            double f = (1 - Exp(-drag * age)) / drag, terminal = gravity / drag;
            return (x + vx * f, y + terminal * age + (vy - terminal) * f);
        }

        internal static (double x, double y, double vx, double vy, bool landed, double at) Toss(
            double x, double y, double vx, double vy, double age, double gravity, double floor)
        {
            double at = gravity <= 0 ? double.PositiveInfinity :
                (-vy + Sqrt(Max(0, vy * vy + 2 * gravity * (floor - y)))) / gravity;
            if (age >= at) return (x + vx * at, floor, 0, 0, true, at);
            return (x + vx * age, y + vy * age + 0.5 * gravity * age * age, vx, vy + gravity * age, false, at);
        }

        internal static (double x, double y, double vx, double vy, bool rest) Bounce(
            double x, double y, double vx, double vy, double age, double gravity, double floor, double elasticity)
        {
            for (int hops = 0; hops < 6; hops++)
            {
                var f = Toss(x, y, vx, vy, age, gravity, floor);
                if (!f.landed) return (f.x, f.y, f.vx, f.vy, false);
                age -= f.at;
                x = f.x;
                y = floor - 0.01;
                vx *= 0.7;
                vy = -(vy + gravity * f.at) * elasticity;
                if (Abs(vy) < 25) break;
            }
            return (x, floor - 0.25, 0, 0, true);
        }
    }
}
