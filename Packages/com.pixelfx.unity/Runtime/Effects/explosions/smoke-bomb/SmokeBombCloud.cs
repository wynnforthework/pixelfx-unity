using static System.Math;

namespace PixelFx
{
    // Patch PixelFX 5294518 explosions/smoke-bomb.js and the unlit cel shading in explosions/_lib.js.
    internal sealed partial class SmokeBombEffect
    {
        private enum Flow { Roller, Core, Plume, Trickle }

        private struct Lobe
        {
            internal Flow Flow;
            internal double Start, Vx, Rise, Depth, InitialRadius, FinalRadius, FadeOffset, Phase;
            internal double X, Elevation, Age, Radius, Thin;
        }

        private static readonly Flow[] Pattern =
            { Flow.Roller, Flow.Roller, Flow.Core, Flow.Core, Flow.Plume, Flow.Trickle };
        private readonly Lobe[] lobes = new Lobe[52];
        private readonly int[] drawOrder = new int[52];

        private void ResetCloud()
        {
            for (int i = 0; i < lobes.Length; i++)
            {
                Flow flow = Pattern[i % Pattern.Length];
                int side = Side();
                double angle = flow == Flow.Roller || flow == Flow.Trickle
                    ? (side > 0 ? -random.Range(0, 0.25) : PI + random.Range(0, 0.25))
                    : -PI / 2 + random.Range(-0.6, 0.6);
                // JS evaluates all four alternatives before indexing each array.
                double speed = Select(flow, random.Range(70, 170), random.Range(0, 25), random.Range(45, 95), random.Range(20, 60));
                double radius = Select(flow, random.Range(12, 17), random.Range(16, 22), random.Range(13, 18), random.Range(14, 19));
                lobes[i] = new Lobe
                {
                    Flow = flow,
                    Start = flow == Flow.Trickle ? Pop + random.Range(0.45, 1.5)
                        : Pop + 0.6 * Pow((double)i / (lobes.Length - 1), 1.6) + random.Range(0, 0.03),
                    Vx = Cos(angle) * speed, Rise = -Sin(angle) * speed, Depth = random.Range(-1, 1),
                    InitialRadius = random.Range(5, 8), FinalRadius = radius,
                    FadeOffset = random.Range(-0.45, 0.4), Phase = random.Range(0, Tau)
                };
                // Depth is constant. Sort the indices once, keeping emission order for the RNG.
                int j = i;
                while (j > 0 && lobes[drawOrder[j - 1]].Depth > lobes[i].Depth)
                {
                    drawOrder[j] = drawOrder[j - 1];
                    j--;
                }
                drawOrder[j] = i;
            }
        }

        private static double Select(Flow flow, double roller, double core, double plume, double trickle) =>
            flow == Flow.Roller ? roller : flow == Flow.Core ? core : flow == Flow.Plume ? plume : trickle;

        private static double Lift(Flow flow, double age)
        {
            switch (flow)
            {
                case Flow.Roller: return 14 * Smooth(0.7, 1.6, age);
                case Flow.Core: return 3 + 9 * Smooth(0.8, 1.8, age);
                case Flow.Plume: return 6 + 12 * Smooth(0.3, 1.4, age);
                default: return 10 * Smooth(0.8, 1.6, age);
            }
        }

        private static double Radius(in Lobe b, double t) =>
            (b.InitialRadius + (b.FinalRadius - b.InitialRadius) * (1 - Exp(-b.Age / 0.28)))
            * (1 + 0.05 * Sin(t * 3 + b.Phase)) * (1 + 0.35 * b.Thin);

        private void AdvanceCloud()
        {
            if (!popped) return;
            double wind = 6 * Smooth(1.8, 3.2, time);
            for (int i = 0; i < lobes.Length; i++)
            {
                ref var b = ref lobes[i];
                if (time < b.Start) continue;
                if (b.Age == 0)
                {
                    b.X = can.X + random.Range(-2, 2);
                    b.Elevation = 1;
                }
                b.Age += Step;
                b.Vx -= b.Vx * 2.4 * Step;
                b.Rise += Lift(b.Flow, b.Age) * Step;
                b.Rise -= b.Rise * 1.6 * Step;
                b.X += (b.Vx + wind) * Step;
                b.Elevation = Max(0, b.Elevation + b.Rise * Step);
                b.Thin = Smooth(2.5 + b.FadeOffset, 3.9 + b.FadeOffset * 0.6, time);
                if (!full || b.Thin <= 0.12 || b.Thin >= 0.85 || !Chance(1.8 * Step)) continue;
                double r = Radius(b, time), life = Min(random.Range(1, 1.6), Duration - 0.15 - time);
                if (life > 0.3)
                    Spawn(Kind.Vapour, b.X + random.Range(-r, r) * 0.5, -(b.Elevation + r * 1.4),
                        wind + random.Range(-6, 10), -random.Range(8, 20), life, colors[4], r * random.Range(0.3, 0.45));
            }
        }

        // Both passes are lit relative to the highest point of the whole cloud.
        private double CloudTop()
        {
            double top = 0;
            for (int i = 0; i < lobes.Length; i++)
            {
                ref var b = ref lobes[i];
                if (b.Age == 0) continue;
                b.Radius = Radius(b, time);
                top = Min(top, -(b.Elevation + b.Radius * 1.92));
            }
            return top;
        }

        private void DrawCloud(bool back, double top)
        {
            foreach (int i in drawOrder)
            {
                ref var b = ref lobes[i];
                if (b.Age == 0 || (b.Depth < -0.35) != back) continue;
                double r = b.Radius, y = -(b.Elevation + r * 0.92) + b.Depth * 2.5;
                double alpha = Min(1, b.Age / 0.05) * Pow(1 - b.Thin, 1.4) * 0.97
                    * (1 - Smooth(-OriginY + 34, -OriginY + 6, y - r));
                if (alpha <= 0.01) continue;
                int shade = (y - top) / Max(20, -top) > 0.55 ? 1 : 0;
                if (b.Thin > 0.6) shade++;
                if (back) shade++;
                DrawLobe(b.X, y, r, alpha, shade);
            }
        }

        private void DrawLobe(double cx, double cy, double r, double alpha, int shade)
        {
            double rim = 1 - Min(0.35, 1.6 / r);
            double soft = alpha * (0.55 + 0.4 * (1 - alpha));
            for (int y = (int)Floor(cy - r); y <= cy + r; y++)
            {
                double dy = (y + 0.5 - cy) / r;
                if (dy * dy >= 1) continue;
                double halfWidth = r * Sqrt(1 - dy * dy);
                for (int x = (int)Floor(cx - halfWidth - 0.5); x <= cx + halfWidth; x++)
                {
                    double dx = (x + 0.5 - cx) / r, d2 = dx * dx + dy * dy;
                    if (d2 > 1) continue;
                    double light = -0.42 * dx - 0.78 * dy + 0.46 * Sqrt(1 - d2);
                    int tone = light > 0.66 && d2 > 0.16 ? 0 : light > 0.16 ? 1
                        : light > -0.3 ? 2 : light < -0.64 ? 4 : 3;
                    painter.BlendPixel(x, y, colors[5 - Min(4, tone + shade)], d2 <= rim * rim ? alpha : soft);
                }
            }
        }
    }
}
