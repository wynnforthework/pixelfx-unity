namespace PixelFx
{
    public struct PixelFxRandom
    {
        private uint state;

        public PixelFxRandom(int seed)
        {
            state = unchecked((uint)seed);
            if (state == 0) state = 1;
        }

        public PixelFxRandom(int seed, int index)
        {
            unchecked
            {
                uint h = Hash(0x9e3779b9, seed);
                state = Hash(h, index);
                if (state == 0) state = 1;
            }
        }

        public PixelFxRandom(int seed, int index, int stream)
        {
            state = Hash(Hash(Hash(0x9e3779b9, seed), index), stream);
            if (state == 0) state = 1;
        }

        public PixelFxRandom(int seed, int index, int stream, int frame)
        {
            state = Hash(Hash(Hash(Hash(0x9e3779b9, seed), index), stream), frame);
            if (state == 0) state = 1;
        }

        public static PixelFxRandom Hashed(int seed) => new PixelFxRandom(unchecked((int)Hash(0x9e3779b9, seed)));

        private static uint Hash(uint h, int value)
        {
            unchecked
            {
                h = (h ^ (uint)value) * 0x85ebca6b;
                h ^= h >> 13;
                h *= 0xc2b2ae35;
                return h ^ (h >> 16);
            }
        }

        public static double At(int x, int seed) => Hash(Hash(0x9e3779b9, x), seed) / 4294967296.0;

        public static double At(int x, int y, int seed) =>
            Hash(Hash(Hash(0x9e3779b9, x), y), seed) / 4294967296.0;

        public static double At(int seed, int frame, int index, int stream) =>
            Hash(Hash(Hash(Hash(0x9e3779b9, seed), frame), index), stream) / 4294967296.0;

        public double Range(double a, double b)
        {
            unchecked
            {
                uint t = state += 0x6d2b79f5;
                t = (t ^ (t >> 15)) * (t | 1);
                t ^= t + (t ^ (t >> 7)) * (t | 61);
                return a + (b - a) * ((t ^ (t >> 14)) / 4294967296.0);
            }
        }
    }
}
