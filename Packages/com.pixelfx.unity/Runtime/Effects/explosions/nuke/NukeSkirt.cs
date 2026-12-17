using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 explosions/nuke.js. See NOTICE.txt.
    internal sealed partial class NukeEffect
    {
        private struct Wisp
        {
            internal double X, Y, Height, Size, Width, Evaporation, DriftX, DriftY;
        }

        private readonly Wisp[] veil, skirt;

        private void ResetSkirt()
        {
            for (int i = 0; i < veil.Length; i++)
            {
                double angle = -PI * ((i + random.Range(0.2, 0.8)) / veil.Length);
                veil[i] = NewWisp(angle, 0, 6, 0.97, 0.2);
            }
            for (int i = 0; i < skirt.Length; i++)
                skirt[i] = NewWisp(random.Range(0, Tau), random.Range(0, 1), 5, 0.9, 0.4);
        }

        private Wisp NewWisp(double angle, double height, double size, double width, double drift) => new Wisp
        {
            X = Cos(angle), Y = Sin(angle), Height = height,
            Size = random.Range(size, size + 4), Width = random.Range(width, 1.06),
            Evaporation = random.Range(0.6, 1.3), DriftX = random.Range(-1, 1), DriftY = random.Range(-1, drift)
        };

        // Both halves of the condensation skirt sit behind the actor, wrapping the cloud itself.
        private void DrawSkirt(bool back)
        {
            double u = (time - 0.55) / (1.75 - 0.55);
            if (!full || u <= 0 || u >= 1) return;
            double alpha = Min(1, u / 0.06) * Pow(1 - u, 1.5) * 0.6;
            double span = (Ring + Tube) * 1.1, bottom = capY * 0.55;
            if (!back)
            {
                foreach (var q in veil)
                {
                    double ev = u * u * q.Evaporation, r = span * q.Width * (1 + ev * 0.2);
                    painter.SoftDisc(q.X * r + q.DriftX * ev * 10,
                        capY + q.Y * (Tube * 1.15 + 6) * q.Width + q.DriftY * ev * 8,
                        q.Size * (1 - 0.5 * u), White, alpha * 0.38, 0);
                }
            }
            foreach (var q in skirt)
            {
                if ((q.Y < 0) != back) continue;
                double r = (span * 0.82 + (13 - span * 0.82) * Pow(q.Height, 0.6)) * q.Width;
                double ev = u * u * q.Evaporation;
                painter.SoftDisc(q.X * r * (1 + ev * 0.25) + q.DriftX * ev * 10,
                    Top + (bottom - Top) * q.Height + q.Y * r * 0.18 + q.DriftY * ev * 8,
                    q.Size * (1 - 0.55 * u), White, alpha * (back ? 0.3 : 0.55) * (1 - q.Height * 0.3), 0);
            }
            if (u >= 0.7) return;
            for (int i = 0; i < 64; i++)
            {
                double angle = i / 64.0 * Tau, z = Sin(angle);
                if ((z < 0) != back) continue;
                painter.Dot(Cos(angle) * 16.25 * (1 + u * 0.6), bottom + 2 + z * 16.25 * 0.22,
                    White, (1 - u / 0.7) * (back ? 0.6 : 1));
            }
        }
    }
}
