using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal sealed partial class SmallExplosionParticles
    {
        private static readonly uint[] FireRamp =
        {
            White, Hex(0xfff3a6), Hex(0xffe26b), Hex(0xffc23d), Hex(0xff8a2a),
            Hex(0xf2561d), Hex(0xc9281f), Hex(0x8a1f17), Hex(0x4a1712),
        };

        internal void DrawBack(PixelPainter painter)
        {
            DrawParticles(painter, true, FireRamp);
            DrawBlazes(painter);
        }

        internal void DrawFront(PixelPainter painter)
        {
            DrawRocks(painter);
            DrawParticles(painter, false, FireRamp);
        }
    }
}
