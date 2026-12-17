using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Shared by lightning effects with a hot spark stream and a cooling footprint.
    // Patch PixelFX 5294518 lightning/_lib.js. See NOTICE.txt for MIT credits.
    internal static class LightningImpact
    {
        // Both upstream particle lists consume the same random stream at spawn time.
        // The orange sparks are drawn last and bounce using the same 120 Hz physics.
        internal sealed class HotSparks : ExplosionParticles
        {
            internal HotSparks() : base(1, default, 0,
                (Hex(0xfff3a6), Hex(0xffe26b), Hex(0xff8a2a), Hex(0xf2561d))) { }

            protected override void ResetEmission() { }

            internal void Add(ref PixelFxRandom stream, double x, double y, double vx, double vy, double life, bool ember = false)
            {
                random = stream;
                Spawn(ember ? Kind.Ember : Kind.Spark, x, y, vx, vy, life);
                stream = random;
            }

            internal void Draw(PixelPainter painter) => DrawParticles(painter);
        }

        private static readonly uint[] Heat =
        {
            White, Hex(0xfff3a6), Hex(0xffe26b), Hex(0xffc23d), Hex(0xff8a2a),
            Hex(0xf2561d), Hex(0xc9281f), Hex(0x8a1f17), Hex(0x4a1712)
        };

        internal static uint HeatColor(double heat) =>
            Heat[(int)Floor((1 - Clamp(heat, 0, 1)) * (Heat.Length - 1))];

        internal static void Scorch(PixelPainter painter, double center, double radius, double temperature, double fade)
        {
            if (fade <= 0) return;
            for (int y = 0; y <= 2; y++)
            for (int x = (int)Floor(center - radius); x <= Ceiling(center + radius); x++)
            {
                double dx = (x + 0.5 - center) / radius, dy = (y + 0.5) / 2.5;
                double d = Sqrt(dx * dx + dy * dy);
                if (d > 1) continue;
                double noise = PixelFxRandom.At(x, y, 41), heat = temperature * (1.25 - d) - noise * 0.35;
                if (heat > 0.06)
                {
                    uint color = HeatColor(heat);
                    painter.Dot(x, y, color, fade);
                    if ((x & 3) == 0) painter.Glow(x + 0.5, y, 6, color, 0.18 * heat * fade);
                }
                else painter.Dot(x, y, d < 0.5 ? Hex(0x110c16) : Hex(0x1c1522),
                    (d < 0.95 - noise * 0.3 ? 1 : 1 - d) * fade);
            }
        }
    }
}
