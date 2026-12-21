using System;

namespace NightCast.Core
{
    /// <summary>
    /// Operaciones matematicas puras en C# para mantener NightCast.Core
    /// desacoplado de UnityEngine y 100% testeable.
    /// </summary>
    public static class CoreMath
    {
        public const float Pi = 3.14159265358979323846f;

        public static float Clamp(float value, float min, float max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        public static int Clamp(int value, int min, int max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        public static float Clamp01(float value)
        {
            if (value < 0f) return 0f;
            if (value > 1f) return 1f;
            return value;
        }

        public static float Max(float a, float b) => a > b ? a : b;
        public static int Max(int a, int b) => a > b ? a : b;
        public static float Min(float a, float b) => a < b ? a : b;
        public static int Min(int a, int b) => a < b ? a : b;
        public static float Abs(float value) => value < 0f ? -value : value;
        public static float Sign(float value) => value >= 0f ? 1f : -1f;

        public static int RoundToInt(float value)
        {
            return (int)Math.Round(value, MidpointRounding.AwayFromZero);
        }

        public static float Sin(float radians) => (float)Math.Sin(radians);
        public static float Pow(float f, float p) => (float)Math.Pow(f, p);

        public static float MoveTowards(float current, float target, float maxDelta)
        {
            if (Abs(target - current) <= maxDelta) return target;
            return current + Sign(target - current) * maxDelta;
        }

        public static float Lerp(float a, float b, float t)
        {
            return a + (b - a) * Clamp01(t);
        }

        public static float InverseLerp(float a, float b, float value)
        {
            if (Abs(b - a) < 1e-6f) return 0f;
            return Clamp01((value - a) / (b - a));
        }
    }

    /// <summary>
    /// Proveedor inyectable de aleatoriedad para permitir pruebas unitarias deterministas en Core.
    /// </summary>
    public interface IRandomProvider
    {
        /// <summary>Devuelve un valor en [0.0, 1.0).</summary>
        float NextFloat();

        /// <summary>Devuelve un valor en [min, max).</summary>
        float Range(float min, float max);

        /// <summary>Devuelve un entero en [minInclusive, maxExclusive).</summary>
        int Range(int minInclusive, int maxExclusive);
    }

    public sealed class SystemRandomProvider : IRandomProvider
    {
        public static readonly SystemRandomProvider Shared = new SystemRandomProvider();

        private readonly Random _rng;
        private readonly object _sync = new object();

        public SystemRandomProvider()
        {
            _rng = new Random();
        }

        public SystemRandomProvider(int seed)
        {
            _rng = new Random(seed);
        }

        public float NextFloat()
        {
            lock (_sync)
            {
                return (float)_rng.NextDouble();
            }
        }

        public float Range(float min, float max)
        {
            if (max <= min) return min;
            return min + NextFloat() * (max - min);
        }

        public int Range(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive) return minInclusive;
            lock (_sync)
            {
                return _rng.Next(minInclusive, maxExclusive);
            }
        }
    }
}
