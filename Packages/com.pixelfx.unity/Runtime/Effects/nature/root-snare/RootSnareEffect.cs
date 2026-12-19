using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 nature/root-snare.js and nature/_lib.js.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class RootSnareEffect : NatureEffect
    {
        internal const int Width = 128, Height = 96, OriginX = 64, OriginY = 78;
        internal const double Period = 2.7;
        private const int Segments = 48;
        private const double Cinch = 0.62, Break = 1.75;
        private static readonly (int x, int y)[] Snaps = { (-8, -6), (8, -10), (-7, -15) };

        private struct Root
        {
            internal double Start, Direction, Turns, Radius, Leg, Height, At, First, Second;
            internal bool Burst;
        }

        private readonly Root[] roots = new Root[5];
        private readonly (double x, double y, double z, double s)[] points = new (double, double, double, double)[Segments + 1];
        private readonly (double x, int y)[,] cracks = new (double, int)[2, 14];
        private readonly int[] crackLengths = new int[2];
        private readonly PixelFxActorMask preview;
        private readonly NatureStone facets;
        private readonly uint[] bark;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new RootSnareEffect(timeline).Render;

        private RootSnareEffect(PixelFxTimeline timeline) : base(timeline)
        {
            if (timeline.PreviewActor) preview = HitFlashPreviewActor.CreateMask();
            if (full)
            {
                // Five roots each shed four pieces on emergence and twelve on release.
                chips = new Chip[roots.Length * 16];
                for (int i = 0; i < chips.Length; i++) chips[i].Points = new (double, double)[7];
                facets = new NatureStone();
                // Align the seven bark tones to NatureStone's eight slots, keeping its dark rim.
                bark = new[] { colors[0], colors[1], colors[1], colors[2], colors[2], colors[3], colors[4], colors[5] };
            }
            ResetEmission();
        }

        private static double BarkWidth(double s) => 1.4 + 3.6 * Pow(1 - s, 0.8);

        private void Path(Root r, double cinch)
        {
            for (int i = 0; i <= Segments; i++)
            {
                double s = (double)i / Segments, angle = r.Start + r.Direction * Tau * r.Turns * s;
                double radius = Lerp(r.Radius, r.Leg - cinch * 1.6, Cubic(Min(1, s * 3.5))), z = Sin(angle);
                points[i] = (Cos(angle) * radius, -r.Height * Pow(s, 1.05) + z * radius * 0.34, z, s);
            }
        }

        private void Roots(bool back)
        {
            double squeeze = Smooth(Cinch - 0.03, Cinch + 0.05, time) * (1 - 0.4 * Smooth(Cinch + 0.05, Cinch + 0.25, time));
            foreach (var r in roots)
            {
                if (time <= r.At) continue;
                double growth = Cubic(Unit((time - r.At) / 0.32));
                Path(r, squeeze);
                int count = (int)Floor(Segments * growth);
                for (int i = 0; i < count; i++)
                    if ((points[i].z + points[i + 1].z < 0) == back) Segment(i, back ? 1 : 0);
                if (back) continue;
                Bud(r.First, growth);
                Bud(r.Second, growth);
            }
        }

        private void Segment(int i, int dim)
        {
            var a = points[i];
            var b = points[i + 1];
            double dx = b.x - a.x, dy = b.y - a.y, length = Sqrt(dx * dx + dy * dy);
            if (length == 0) length = 1;
            double nx = -dy / length, ny = dx / length, up = nx * -0.6 + ny * -0.8 > 0 ? 1 : -1;
            double w = BarkWidth(a.s) / 2 + 0.35;
            bool grain = PixelFxRandom.At(Round(a.s * 40), 3) < 0.4;
            int left = (int)Floor(Min(a.x, b.x) - w - 1), right = (int)Ceiling(Max(a.x, b.x) + w + 1);
            int bottom = Min(0, (int)Ceiling(Max(a.y, b.y) + w + 1));
            for (int y = (int)Floor(Min(a.y, b.y) - w - 1); y <= bottom; y++)
            for (int x = left; x <= right; x++)
            {
                double px = x + 0.5 - a.x, py = y + 0.5 - a.y, u = (px * dx + py * dy) / (length * length);
                if (u < -0.2 || u > 1.2) continue;
                double d = px * nx + py * ny;
                if (Abs(d) > w) continue;
                double q = Abs(d) / w;
                bool lit = d * up > 0;
                int shade = q > 0.72 ? (lit ? 7 : 1) : lit ? (q > 0.3 ? 6 : 5) : q > 0.35 ? 2 : 3;
                if (q < 0.25 && grain) shade = 4;
                painter.Dot(x, y, colors[Max(1, shade - dim)]);
            }
            if (i % 7 == 3 && w > 1.2)
                painter.Dot(a.x - nx * up * (w + 1), a.y - ny * up * (w + 1), colors[2 - dim]);
        }

        private void Bud(double s, double growth)
        {
            var q = points[(int)Floor(s * Segments)];
            double k = Unit((time - Cinch - 0.1 - s * 0.2) / 0.25);
            if (s <= growth && k > 0 && q.z >= 0)
                NatureLeaf.Draw(painter, q.x + 2, q.y - 2, 5 * k, 1.6, -0.6 + Sin(time * 5 + s * 9) * 0.2,
                    0.3, (colors[8], colors[9], colors[10], colors[11]));
        }

        private void FloorCracks()
        {
            double open = Cubic(Unit(time / 0.25)), hot = Smooth(0, 0.3, time) * (1 - Smooth(0.5, 1.4, time));
            double fade = 1 - Smooth(Period - 0.6, Period - 0.15, time);
            for (int i = 0; i < 2; i++)
            {
                int n = Max(2, (int)Ceiling(crackLengths[i] * open));
                for (int k = 1; k < n; k++)
                {
                    var a = cracks[i, k - 1];
                    var b = cracks[i, k];
                    painter.Line(a.x, a.y + 1, b.x, b.y + 1, colors[0], fade);
                    painter.Line(a.x, a.y, b.x, b.y, colors[hot > 0.5 ? 11 : hot > 0.2 ? 10 : 1], fade);
                    if (k % 2 == 0) painter.Glow(b.x, b.y, 6, colors[10], 0.3 * hot);
                }
            }
            double hold = Smooth(0.3, Cinch, time) * (1 - Smooth(Break, Break + 0.3, time)) * (0.8 + 0.2 * Sin(time * 8));
            painter.Glow(0, -12, 30, colors[10], 0.3 * hold);
            painter.Glow(0, -1, 22, colors[11], 0.16 * hold);
        }

        protected override void Draw(PixelFxRenderPass pass)
        {
            if (pass != PixelFxRenderPass.Front)
            {
                FloorCracks();
                if (time < Break) Roots(true);
                if (full) DrawParticles(painter, true);
            }
            if (pass == PixelFxRenderPass.Back) return;
            if (preview != null && pass == PixelFxRenderPass.Combined)
                preview.DrawFill(painter, 0, 0, 32, 0, static (c, _) => Rgb(c.r, c.g, c.b));
            if (time < Break)
            {
                Roots(false);
                double age = time - Cinch;
                if (age > 0 && age < 0.12)
                    foreach (var (x, y) in Snaps)
                        ExplosionDrawing.Sparkle(painter, x, y, 5 * (1 - age / 0.12), colors[7], colors[11], 0.4);
                if (Break - time < 0.05)
                {
                    foreach (var r in roots)
                    {
                        Path(r, 1);
                        foreach (var p in points) if (p.z >= 0) painter.Dot(p.x, p.y, White);
                    }
                }
            }
            if (full)
            {
                for (int i = 0; i < chipCount; i++)
                {
                    ref var c = ref chips[i];
                    if (c.Life > 0) facets.Draw(painter, bark, c.X, c.Y, c.Size, c.Angle, c.Points, c.Corners,
                        Min(1, c.Life / 0.25));
                }
                DrawParticles(painter, false);
            }
            lights.Draw(painter);
        }
    }
}
