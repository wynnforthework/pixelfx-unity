using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 pickups/loot-beam.js. See NOTICE.txt.
    internal sealed partial class LootBeamEffect
    {
        private const int BeamHeight = 150;
        private readonly double[] strands = new double[3];

        private static double Swell(double age) => Max(age < 0.5 ? Exp(-age * 7) : 0, Exp(-(Period - age) * 30));

        private void Column(double phase, double beat)
        {
            double q = (phase - 0.22) / 0.42;
            double glint = q > 0 && q < 1 ? 4 + (BeamHeight - 4) * (q * q) : -100;
            int shimmer = (int)Floor(phase * 24), flicker = (int)Floor(phase * 12);
            for (int y = -1; y >= -BeamHeight; y--)
            {
                double h = -y - 0.5, u = h / BeamHeight, fade = 1 - Smooth(0.25, 1, u);
                double w = (4.2 * (1 - 0.45 * u) + 3.2 * Exp(-h / 7)) * (1 + 0.2 * beat);
                int segment = (int)Floor(h / 3 + PixelFxRandom.At((int)Floor(h / 9), 5) * 2);
                if (u > 0.66 && PixelFxRandom.At(segment, flicker, 7) > 1.75 - u * 1.65) continue;
                bool thread = u > 0.58 && PixelFxRandom.At(segment, flicker, 9) < (u - 0.58) * 3;
                int climb = ((h / 30 - phase * 3) % 1 + 1) % 1 < 0.1 ? 1 : 0;
                double trail = glint - h > 0 && glint - h < 18 ? 1 - (glint - h) / 18 : 0;
                int extent = thread ? 0 : (int)Ceiling(w * 1.6);
                double core = 0.2 + 0.18 * (1 - Smooth(0, 0.5, u));
                bool brighten = PixelFxRandom.At(y, shimmer, 3) < 0.05;
                for (int s = 0; s < strands.Length; s++)
                    strands[s] = (s - 1) * w * 0.55 + Sin(h * 0.09 + phase * Tau * (s + 1) + s * 2) * 0.9;
                for (int x = -extent; x <= extent; x++)
                {
                    double d = Abs(x) / w;
                    int level = d < core ? 0 : d < 0.47 ? 1 : d < 0.72 ? 2 : d < 1 ? 3 : 4;
                    foreach (double sx in strands)
                        if (Abs(x - sx) < 0.5) level = Max(0, level - 1);
                    if (brighten && level > 0) level--;
                    if (d < 0.72) level = Max(0, level - climb - (trail > 0.3 ? 1 : 0));
                    double alpha = level <= 2 ? 1 : (1.55 - d) / 0.75 * fade * 1.2;
                    if (alpha <= 0) continue;
                    uint ink = thread ? (u > 0.85 ? colors[6] : White) :
                        level == 0 ? (u > 0.8 ? colors[6] : White) : colors[7 - level];
                    painter.Dot(x, y, ink, alpha);
                }
                double near = Smooth(8, 20, h);
                if ((y & 3) == 0) painter.Glow(0.5, y, w * 2.6 + 6, colors[5], 0.36 * near * (0.3 + 0.7 * fade) * (1 + 0.4 * beat));
                if ((y & 15) == 0) painter.Glow(0.5, y, 34, colors[4], 0.2 * near * (0.25 + 0.75 * fade));
            }
            if (glint > 0)
            {
                PickupDrawing.Glint(painter, 0, -glint, 3.5 * (1 - q * 0.5), colors[6], 0.6);
                painter.Glow(0.5, -glint, 14, colors[5], 0.45);
            }
            ExplosionDrawing.Flare(painter, 0.5, -5, 8 + 3 * beat + Sin(phase * Tau * 4) * 0.8, 0.6 + 0.4 * beat, colors[6], colors[5]);
            painter.Glow(0.5, -16, 16, colors[4], 0.12 + 0.25 * beat);
        }
    }
}
