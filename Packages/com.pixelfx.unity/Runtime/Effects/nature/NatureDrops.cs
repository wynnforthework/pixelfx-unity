using System;
using System.Collections.Generic;
using static System.Math;

namespace PixelFx
{
    // Patch PixelFX 5294518 nature/_lib.js Drops, adapted from Sprite Fusion blood.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class NatureDrops
    {
        private struct Drop
        {
            internal double X, Y, Vx, Vy, Size, Delay;
        }

        private readonly List<Drop> drops = new List<Drop>(128);
        private readonly Action<double, double> landed;

        internal NatureDrops(Action<double, double> landed) => this.landed = landed;

        internal void Clear() => drops.Clear();

        internal void Add(double x, double y, double vx, double vy, double size = 1, double delay = 0) =>
            drops.Add(new Drop { X = x, Y = y, Vx = vx, Vy = vy, Size = size, Delay = delay });

        internal void Update(double dt)
        {
            for (int i = drops.Count - 1; i >= 0; i--)
            {
                var d = drops[i];
                if (d.Delay > 0)
                {
                    d.Delay -= dt;
                    drops[i] = d;
                    continue;
                }
                double previous = d.Y, drag = 0.6 / d.Size;
                d.Vy += 950 * dt;
                d.Vx -= d.Vx * drag * dt;
                d.Vy -= d.Vy * drag * 0.5 * dt;
                d.X += d.Vx * dt;
                d.Y += d.Vy * dt;
                if (d.Vy > 0 && previous <= 0 && d.Y >= 0)
                {
                    landed(d.X, d.Size);
                    drops.RemoveAt(i);
                }
                else drops[i] = d;
            }
        }

        internal void Draw(PixelPainter painter, uint[] colors)
        {
            int n = colors.Length;
            foreach (var d in drops)
            {
                if (d.Delay > 0) continue;
                double speed = Sqrt(d.Vx * d.Vx + d.Vy * d.Vy);
                if (speed == 0) speed = 1;
                double ux = d.Vx / speed, uy = d.Vy / speed, length = Min(5, 0.5 + speed * 0.012);
                painter.Line(d.X - ux * length, d.Y - uy * length, d.X - ux, d.Y - uy, colors[n - 4]);
                painter.Dot(d.X, d.Y, colors[n - 1]);
                if (d.Size > 1)
                {
                    painter.Dot(d.X - ux, d.Y - uy, colors[n - 2]);
                    painter.Dot(d.X + 1, d.Y, colors[n - 3]);
                }
                painter.Glow(d.X, d.Y, 3 + d.Size * 1.5, colors[n - 2], 0.3);
            }
        }
    }
}
