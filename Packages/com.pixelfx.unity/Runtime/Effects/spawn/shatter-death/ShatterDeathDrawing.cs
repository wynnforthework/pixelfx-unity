using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal sealed partial class ShatterDeathEffect
    {
        private void DrawPreviewActor()
        {
            if (facetCount == 0) return;
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                uint ink = cells[y * w + x].Source;
                if (ink != 0) painter.Dot(left + x, top + y, ink);
            }
        }

        private void DrawShell()
        {
            double level = Level;
            int row = (int)Floor(level);
            double shake = time > Crack && time < Burst
                ? ((int)(time * 50) % 2 == 1 ? 1 : -1) * (time > Burst - 0.15 ? 1 : 0.5) : 0;
            double glint = time > Lock ? (time - Lock) * 0.9 % 1.6 : -1;
            for (int y = row; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                ref readonly var cell = ref cells[y * w + x];
                if (cell.Facet < 0) continue;
                double distance = Abs((x + (h - y) * 0.6) / (w + h * 0.6) - glint);
                bool sweep = glint >= 0 && glint <= 1 && distance < 0.07;
                bool rim = y == row && time < Lock, flashWhite = time >= Lock && time < Lock + 0.05;
                // JS compares unsigned shell cells with signed palette entries. The sweep lights
                // even the dark edge, and only unmodified shell cells receive a glass overlay.
                uint ink = sweep ? (distance < 0.035 ? White : colors[6])
                    : rim ? (PixelFxRandom.At(x, 5) < 0.6 ? White : colors[6])
                    : flashWhite ? White : cell.Ink;
                painter.Dot(left + x + shake, top + y, ink);
                if (!cell.Solid && !sweep && !rim && !flashWhite)
                    painter.BlendPixel(left + x + shake, top + y, cell.Glass, 0.3);
            }
            for (int y = Max(0, row - 1); y < h; y++)
            for (int x = -1; x <= w; x++)
                if (!At(x, y) && (At(x - 1, y) || At(x + 1, y) || (At(x, y + 1) && y + 1 >= level) || At(x, y - 1)))
                    painter.Dot(left + x + shake, top + y, colors[0]);

            for (int i = 0; i < spikeCount; i++)
            {
                var s = spikes[i];
                if (time <= s.Birth) continue;
                double u = Clamp((time - s.Birth) / 0.12) - 1;
                double growth = 1 + 3.4 * Pow(u, 3) + 2.4 * u * u;
                FrostNovaEffect.DrawSpike(painter, s.X + shake, s.Base, s.Height * growth, s.Width, s.Lean * growth,
                    colors, time < s.Birth + 0.04, -1);
            }
            if (cracked)
            {
                double k = Clamp((time - Crack) / 0.25);
                foreach (var path in cracks)
                {
                    int n = (int)(path.Count * k);
                    for (int i = 0; i < n; i++)
                    {
                        var pt = points[path.Start + i];
                        bool fresh = i > n - 3 && time - Crack < 0.3;
                        painter.Dot(left + pt.X + shake, top + pt.Y, fresh ? White : colors[7]);
                        if (!fresh) painter.Dot(left + pt.X + shake, top + pt.Y + 1, colors[1]);
                    }
                }
            }
            painter.Glow(0, -18, 30, colors[4], 0.18 * Smooth(0, Lock, time));
            if (time > Lock && time < Lock + 0.18)
                ExplosionDrawing.Sparkle(painter, -4, top + 8, Round(8 * (1 - (time - Lock) / 0.18)), White, colors[5], 0.6);
        }
    }
}
