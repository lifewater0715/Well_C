// Adapted from cinderwatch src/00-util.js makeRng/h2, commit 6640b81286df8b1fd2e5a745b48211c4a9323f83.
// Copyright (c) 2026 kevintngo. MIT: ../../ThirdParty/Cinderwatch/LICENSE.txt
namespace WellC.Unity.Visuals
{
    public sealed class SeededRandom
    {
        private uint state;
        public SeededRandom(uint seed) { state = seed; if (state == 0) state = 1; }
        public float Next()
        {
            unchecked
            {
                state += 0x6D2B79F5;
                uint t = (state ^ (state >> 15)) * (1 | state);
                t = (t + (t ^ (t >> 7)) * (61 | t)) ^ t;
                return (float)((t ^ (t >> 14)) / 4294967296.0);
            }
        }
        public float Range(float a, float b) { return a + (b - a) * Next(); }
        public static uint Hash(int x, int z, uint seed)
        {
            unchecked
            {
                uint h = (uint)x * 0x27d4eb2d ^ (uint)z * 0x165667b1 ^ seed * 0x9e3779b1;
                h = (h ^ (h >> 15)) * 0x85ebca6b;
                h = (h ^ (h >> 13)) * 0xc2b2ae35;
                return h ^ (h >> 16);
            }
        }
    }
}
