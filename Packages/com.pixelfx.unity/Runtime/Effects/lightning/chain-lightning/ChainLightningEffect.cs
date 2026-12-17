using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 lightning/chain-lightning.js. Hop timing, nodes and
    // arcs adapted from Sprite Fusion lightning, MIT, (c) 2026 Hugo Duprez.
    internal sealed partial class ChainLightningEffect : ExplosionParticles
    {
        internal const int Width = 248, Height = 104, OriginX = 40, OriginY = 82;
        internal const float Duration = 1.8f;
        private const double Wind = 0.12, Leap = 0.05, Gap = 0.075, Hold = 0.78, Break = 0.16;
        private static readonly (double X, double Y)[] Nodes = { (10, -16), (58, -22), (104, -30), (150, -19) };
        private static readonly uint[] Heat =
        {
            White, Hex(0xfff3a6), Hex(0xffe26b), Hex(0xffc23d), Hex(0xff8a2a),
            Hex(0xf2561d), Hex(0xc9281f), Hex(0x8a1f17), Hex(0x4a1712)
        };
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly LightningBolt bolt;
        private readonly uint[] colors;
        private readonly double[] ground = new double[Nodes.Length - 1];
        private readonly int effectSeed;

        private ChainLightningEffect(PixelFxTimeline timeline, uint[] sparks)
            : base(timeline.Settings.seed, default, 0, (sparks[0], sparks[1], sparks[2], sparks[3]))
        {
            effectSeed = timeline.Settings.seed;
            painter.LightStrength = timeline.Settings.glow;
            colors = Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            bolt = new LightningBolt(painter, colors, Width, Height, OriginX, OriginY);
            if (timeline.Quality == PixelFxQuality.Full) hot = new HotSparks();
            ResetEmission();
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, sample, strength) => render(pixels, stage, sample, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline)
        {
            var effect = new ChainLightningEffect(timeline,
                Array.ConvertAll(timeline.Settings.sparkPalette, c => Hex(PixelFxLibrary.Pack(c))));
            return (pixels, _, sample, _, pass) => effect.Render(pixels, sample, pass);
        }

        private static double Arrival(int i) => Wind + i * Gap + Leap;
        private static double Release(int i) => Hold + i * 0.05;

        private double Level(int i)
        {
            double age = time - Arrival(i);
            if (age < 0) return 0;
            double hum = age < 0.1 ? (Floor(age * 30) == 1 ? 0.55 : 1)
                : 0.78 + 0.22 * Sin(time * 61 + i) * Sin(time * 23 + i * 2);
            double fade = time - Release(i);
            if (fade < 0) return hum;
            return fade < Break ? hum * (1 - fade / Break) * (Floor(fade * 60) % 3 == 1 ? 0.5 : 1) : 0;
        }

        private void Render(byte[] pixels, double sample, PixelFxRenderPass pass)
        {
            Advance(sample);
            painter.Clear();
            if (pass != PixelFxRenderPass.Front)
            {
                for (int i = 0; i < ground.Length; i++) DrawScorch(i);
                if (hot != null) DrawParticles(painter, true);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                int frame = (int)Floor(time * 30 + 1e-4);
                DrawHand(frame);
                for (int i = 0; i < ground.Length; i++) DrawLink(i, frame);
                if (hot != null)
                {
                    DrawParticles(painter, false);
                    hot.Draw(painter);
                }
                DrawLights();
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false);
        }

        private void DrawHand(int frame)
        {
            double k = time < Wind ? time / Wind : Level(0);
            if (k <= 0.02) return;
            var (x, y) = Nodes[0];
            double radius = (1.2 + 1.6 * k + Sin(time * 53) * 0.4) * Min(1, k * 1.5);
            painter.Circle(x, y, radius + 1.2, colors[4]);
            painter.Circle(x, y, radius, colors[6]);
            painter.Circle(x, y, radius * 0.5, White);
            painter.Glow(x, y, 18, colors[4], 0.6 * k);
            if (time <= Wind * 0.5) return;
            var r = new PixelFxRandom(effectSeed, 5, frame);
            double a = r.Range(0, Tau), d = r.Range(4, 8);
            bolt.Zigzag(ref r, x, y, x + Cos(a) * d, y + Sin(a) * d, 0.4, 0.3);
            bolt.Crackle(0.6 * k, 0.3);
        }

        private void Shape(int i, int frame)
        {
            var r = new PixelFxRandom(effectSeed, 31, i, frame);
            var (x, y) = Nodes[i];
            var (tx, ty) = Nodes[i + 1];
            double dx = tx - x, dy = ty - y;
            bolt.Bowed(ref r, x, y, tx, ty, -Sqrt(dx * dx + dy * dy) * r.Range(0.05, 0.15), 0.2, 0.08);
        }

        private void DrawLink(int i, int frame)
        {
            double start = Wind + i * Gap, age = time - Arrival(i);
            if (time >= start && age < 0)
            {
                double remaining = 1 - (time - start) / Leap;
                Shape(i, -1);
                var head = bolt.DrawLeader(1 - remaining * remaining, 0.75);
                painter.Circle(head.X, head.Y, 2, White);
                painter.Glow(head.X, head.Y, 16, colors[5], 0.7);
            }
            double power = Level(i), end = Release(i) + Break;
            if (power > 0)
            {
                Shape(i, frame >> 1);
                bolt.Stroke(power, 0.75, false);
            }
            else if (time >= end && time < end + 0.35)
            {
                double k = 1 - (time - end) / 0.35;
                Shape(i, (int)Floor(end * 15));
                bolt.Trace(k > 0.5 ? colors[4] : colors[2], k * 0.9);
            }
            var (x, y) = Nodes[i + 1];
            if (age >= 0 && age < 0.09)
            {
                double flash = 1 - age / 0.09;
                painter.Circle(x, y, 6 * flash + 1.5, colors[5]);
                painter.Circle(x, y, 5 * flash, White);
                ExplosionDrawing.Sparkle(painter, x, y, Round(10 * flash), colors[6], colors[4], 0.6);
            }
            if (power <= 0.05) return;
            double radius = (2.6 + Sin(time * 47 + i) * 0.7) * power;
            painter.Circle(x, y, radius + 1.5, colors[2]);
            painter.Circle(x, y, radius + 0.7, colors[5]);
            painter.Circle(x, y, radius * 0.6, White);
            painter.Glow(x, y, 26, colors[4], 0.6 * power);
            painter.Glow(x, y, 8, colors[6], 0.5 * power);

            var r = new PixelFxRandom(effectSeed, 11, i, frame);
            for (int j = 0; j < (age < 0.12 ? 2 : 1); j++)
            {
                double a = r.Range(0, Tau), b = a + (r.Range(0, 1) < 0.5 ? -1 : 1) * r.Range(0.5, 1);
                double d0 = r.Range(4, 6), d1 = r.Range(5, 8);
                bolt.Zigzag(ref r, x + Cos(a) * d0, y + Sin(a) * d0, x + Cos(b) * d1, y + Sin(b) * d1, 0.35, 0);
                bolt.Crackle(r.Range(0.45, 0.7) * power, 0.25);
            }
            if (r.Range(0, 1) >= 0.3 * power) return;
            double gx = ground[i] + r.Range(-3, 3);
            bolt.Zigzag(ref r, x + r.Range(-2, 2), y + 3, gx, -0.5, 0.3, 0.35);
            bolt.Crackle(0.75 * power, 0.35);
            painter.Glow(gx, -1, 12, colors[5], 0.5 * power);
            painter.Dot(gx, -1, White);
        }

        private void DrawScorch(int index)
        {
            double age = time - Arrival(index);
            if (age < 0 || time >= 1.75) return;
            double temperature = Min(1, age / 0.2) * Pow(Clamp(1 - (time - Release(index)) / 0.7, 0, 1), 1.3) * 0.9;
            double u = Clamp((time - 1.35) / (1.75 - 1.35), 0, 1);
            double fade = 1 - u * u * (3 - 2 * u), center = ground[index];
            for (int y = 0; y <= 2; y++)
            for (int x = (int)Floor(center - 7); x <= Ceiling(center + 7); x++)
            {
                double dx = (x + 0.5 - center) / 7, dy = (y + 0.5) / 2.5;
                double d = Sqrt(dx * dx + dy * dy);
                if (d > 1) continue;
                double noise = PixelFxRandom.At(x, y, 41), heat = temperature * (1.25 - d) - noise * 0.35;
                if (heat > 0.06)
                {
                    uint color = Heat[(int)Floor((1 - Min(1, heat)) * (Heat.Length - 1))];
                    painter.Dot(x, y, color, fade);
                    if ((x & 3) == 0) painter.Glow(x + 0.5, y, 6, color, 0.18 * heat * fade);
                }
                else painter.Dot(x, y, d < 0.5 ? Hex(0x110c16) : Hex(0x1c1522),
                    (d < 0.95 - noise * 0.3 ? 1 : 1 - d) * fade);
            }
        }
    }
}
