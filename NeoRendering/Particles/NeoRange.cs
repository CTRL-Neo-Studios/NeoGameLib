using System;

namespace NeoGameLib.NeoRendering.Particles;

/// <summary>
/// A random float between Min and Max, picked fresh for every particle. Max null = always Min.
/// </summary>
/// <remarks>
/// <para>From code a float or a tuple converts to a range by itself: <c>Lifetime = 1.5f</c> or <c>Lifetime = (0.5f, 1f)</c>.</para>
/// <para>In files: <c>{ "min": 0.5, "max": 1 }</c>, or <c>{ "min": 2 }</c> for a fixed value.</para>
/// </remarks>
public sealed record NeoRange(float Min, float? Max = null)
{
    public float Sample(Random random)
    {
        if (Max is not float max || max == Min) return Min;
        return Min + (max - Min) * random.NextSingle();
    }

    public static implicit operator NeoRange(float value) => new(value);
    public static implicit operator NeoRange((float min, float max) range) => new(range.min, range.max);
}
