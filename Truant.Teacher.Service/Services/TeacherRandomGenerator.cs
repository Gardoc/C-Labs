namespace Truant.Teacher.Service.Services;

internal sealed class TeacherRandomGenerator
{
    private ulong state;

    public TeacherRandomGenerator(ulong seed) => state = seed == 0 ? 1UL : seed;

    public long State => unchecked((long)state);

    public double NextDouble()
    {
        ulong value = state;
        value ^= value << 13;
        value ^= value >> 7;
        value ^= value << 17;
        state = value == 0 ? 1UL : value;
        return (state >> 11) * (1.0 / (1UL << 53));
    }

    public int Next(int minValue, int maxValue)
    {
        if (minValue >= maxValue)
            throw new ArgumentOutOfRangeException(nameof(maxValue));
        return minValue + (int)(NextDouble() * (maxValue - minValue));
    }
}
