namespace MemoryMatch.Core
{
    /// <summary>xorshift32. Same seed gives the same sequence on every runtime (FR-003).</summary>
    public sealed class DeterministicRandom
    {
        const uint DefaultState = 2463534242u;

        uint state;

        public DeterministicRandom(int seed)
        {
            state = seed == 0 ? DefaultState : unchecked((uint)seed);
        }

        public int Next(int maxExclusive)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return (int)(state % (uint)maxExclusive);
        }
    }
}
