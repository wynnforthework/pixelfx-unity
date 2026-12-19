using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 pickups/_lib.js. Sprite Fusion pickup, MIT, copyright (c) 2026 Hugo Duprez.
    // See NOTICE.txt.
    internal sealed class PickupLayer
    {
        // Scratch space stays local to a renderer. Outlines never sample the actor or background.
        private readonly uint[] pixels;
        private readonly uint[] border;
        private readonly int width, height;
        private int left, top;

        internal PickupLayer(int width, int height)
        {
            this.width = width;
            this.height = height;
            pixels = new uint[width * height];
            border = new uint[pixels.Length];
        }

        internal void Begin(int x, int y)
        {
            left = x;
            top = y;
            Array.Clear(pixels, 0, pixels.Length);
        }

        internal uint this[int x, int y]
        {
            get => (uint)(x - left) < width && (uint)(y - top) < height
                ? pixels[(y - top) * width + x - left] : 0;
            set
            {
                if ((uint)(x - left) < width && (uint)(y - top) < height)
                    pixels[(y - top) * width + x - left] = value;
            }
        }

        internal void Outline(uint color)
        {
            for (int row = 0; row < height; row++)
            for (int col = 0; col < width; col++)
            {
                int i = row * width + col;
                border[i] = pixels[i] != 0 ? pixels[i] :
                    (col > 0 && pixels[i - 1] != 0) || (col + 1 < width && pixels[i + 1] != 0) ||
                    (row > 0 && pixels[i - width] != 0) || (row + 1 < height && pixels[i + width] != 0) ? color : 0;
            }
            Array.Copy(border, pixels, pixels.Length);
        }

        internal void Draw(PixelPainter p, int dx = 0, int dy = 0, double alpha = 1)
        {
            for (int i = 0; i < pixels.Length; i++)
                if (pixels[i] != 0) p.Dot(left + i % width + dx, top + i / width + dy, pixels[i], alpha);
        }
    }
}
