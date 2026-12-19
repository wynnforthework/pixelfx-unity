using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 ice/frost-nova.js and core/sim.js crystal. See NOTICE.txt.
    internal sealed partial class FrostNovaEffect
    {
        private struct Site
        {
            internal double X, Height, Start, Phase;
            internal int First, Count;
            internal bool Back, Sprayed;
        }

        private struct Spike
        {
            internal double Offset, Height, Width, Lean;
        }

        // Per side, 2 triples, 3 pairs and 4 single spikes. Reuse the layout buffers on rewind.
        private readonly Site[] sites = new Site[18];
        private readonly Spike[] spikes = new Spike[32];

        private void LayoutCrystals()
        {
            int site = 0, part = 0;
            for (int side = -1; side <= 1; side += 2)
            {
                Ring(side, 0, 0.15, 0.24, 24, 32, 10, 13);
                Ring(side, 1, 0.36, 0.52, 13, 19, 7, 9);
                Ring(side, 2, 0.62, 0.90, 5, 10, 4, 6);
            }

            void Ring(int side, int index, double near, double far, int low, int high, int narrow, int wide)
            {
                int count = index + 2, children = 2 - index;
                for (int i = 0; i < count; i++)
                {
                    double q = near + (far - near) * (i + random.Range(0.2, 0.8)) / count;
                    double height = random.Range(low, high), width = random.Range(narrow, wide);
                    int first = part;
                    spikes[part++] = new Spike { Height = height, Width = width, Lean = side * height * random.Range(0.1, 0.28) };
                    for (int j = 0; j < children; j++)
                    {
                        int direction = j == 0 ? side : -side;
                        double h = height * random.Range(0.4, 0.62);
                        spikes[part++] = new Spike
                        {
                            Offset = direction * random.Range(0.3, 0.5) * width,
                            Height = h, Width = width * 0.62, Lean = direction * h * random.Range(0.35, 0.6)
                        };
                    }
                    // Invert the cubic wave so each cluster grows just after the wave reaches it.
                    sites[site++] = new Site
                    {
                        X = side * q * reach, Height = height, First = first, Count = children + 1,
                        Back = (i + index + (side > 0 ? 1 : 0)) % 2 == 1,
                        Start = Charge + Spread * (1 - Pow(1 - q, 1.0 / 3)) + random.Range(0, 0.03),
                        Phase = random.Range(0, 1)
                    };
                }
            }
        }

        private void DrawCrystals(bool back)
        {
            double melt = Sink;
            if (melt >= 1 || time < Charge) return;
            foreach (var site in sites)
            {
                if (site.Back != back || time < site.Start) continue;
                double age = time - site.Start, t = Clamp(age / 0.1) - 1;
                double scale = (1 + 3.6 * t * t * t + 2.6 * t * t) * (1 - melt);
                double glint = ((age * 0.7 + site.Phase * 3) % 1.6) / 0.5;
                // Draw the small branches before the main spike.
                for (int i = site.First + site.Count - 1; i >= site.First; i--)
                {
                    var s = spikes[i];
                    DrawSpike(painter, site.X + s.Offset, back ? -1 : 0, s.Height * scale, s.Width * (1 - 0.3 * melt),
                        s.Lean * scale, back ? dim : colors, age < 0.03, glint <= 1 ? glint : -1);
                }
            }
        }

        internal static void DrawSpike(PixelPainter painter, double x, int bottom, double height, double width, double lean, uint[] ramp, bool flash, double glint)
        {
            if (height < 1.5) return;
            double ridgeBase = x - width * 0.14;
            bool Inside(int px, int py)
            {
                double u = (bottom - (py + 0.5)) / height;
                return u >= 0 && u <= 1 && Abs(px + 0.5 - (x + lean * u)) <= width * 0.5 * (1 - u) + 0.35;
            }

            int left = (int)Floor(x - width * 0.5 - Abs(lean) - 2);
            int right = (int)Ceiling(x + width * 0.5 + Abs(lean) + 2);
            for (int y = (int)Floor(bottom - height) - 1; y < bottom; y++)
            {
                double u = (bottom - (y + 0.5)) / height, ridge = ridgeBase + (x + lean - ridgeBase) * u;
                double center = x + lean * u, half = width * 0.5 * (1 - u) + 0.35;
                for (int px = left; px <= right; px++)
                {
                    if (!Inside(px, y))
                    {
                        if (Inside(px - 1, y) || Inside(px + 1, y) || Inside(px, y + 1) || (y < bottom - 1 && Inside(px, y - 1)))
                            painter.Dot(px, y, ramp[0]);
                        continue;
                    }
                    double fx = px + 0.5, fromLeft = fx - (center - half), fromRight = center + half - fx;
                    uint ink;
                    if (flash || u > 0.9) ink = White;
                    else if (Abs(fx - ridge) < 0.55) ink = ramp[6];
                    else if (fx < ridge) ink = ramp[fromLeft < 1 ? 6 : fromLeft / Max(1, ridge - (center - half)) > 0.55 ? 5 : 4];
                    else ink = ramp[fromRight < 1.2 ? 1 : (fx - ridge) / Max(1, center + half - ridge) > 0.5 ? 2 : 3];
                    if (!flash && glint >= 0 && fx <= ridge + 0.6)
                    {
                        double d = Abs(u - glint);
                        if (d < 0.05) ink = White;
                        else if (d < 0.1) ink = ramp[6];
                    }
                    painter.Dot(px, y, ink);
                }
            }
        }
    }
}
