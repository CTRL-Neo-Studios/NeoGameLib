using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;

namespace NeoGameLib.NeoRendering.Particles;

/// <summary>
/// A multiplier over a particle's lifetime, linearly interpolated between keys. Before the first key and after the last key the curve holds that key's value.
/// </summary>
/// <remarks>
/// <para>No keys = default 1</para>
/// </remarks>
/// <example>
/// <c>NeoCurve.Linear(1f, 0f)</c> shrinks to nothing, <c>NeoCurve.Of(0f, 1f, 1f, 0f)</c> grows in, holds, then shrinks out.
/// </example>
public sealed record NeoCurve(List<NeoCurveKey> Keys = null)
{
    public List<NeoCurveKey> Keys { get; init; } = Sorted(Keys);

    public float Evaluate(float t)
    {
        List<NeoCurveKey> keys = Keys;
        if (keys is null || keys.Count == 0) return 1f;
        if (t <= keys[0].Time) return keys[0].Value;

        for (int i = 1; i < keys.Count; i++)
        {
            NeoCurveKey b = keys[i];
            if (t > b.Time) continue;

            NeoCurveKey a = keys[i - 1];
            float span = b.Time - a.Time;
            return span <= 0f ? b.Value : MathHelper.Lerp(a.Value, b.Value, (t - a.Time) / span);
        }

        return keys[^1].Value;
    }

    /// <summary>A flat curve.</summary>
    public static NeoCurve Constant(float value) => new(new List<NeoCurveKey> { new(0f, value) });

    /// <summary>A straight line from the start of the lifetime to the end.</summary>
    public static NeoCurve Linear(float from, float to) => new(new List<NeoCurveKey> { new(0f, from), new(1f, to) });

    /// <summary>Values spread evenly across the lifetime: the first at 0, the last at 1.</summary>
    public static NeoCurve Of(params float[] values)
    {
        List<NeoCurveKey> keys = new(values.Length);
        for (int i = 0; i < values.Length; i++)
            keys.Add(new NeoCurveKey(values.Length == 1 ? 0f : i / (float)(values.Length - 1), values[i]));
        return new NeoCurve(keys);
    }

    private static List<NeoCurveKey> Sorted(List<NeoCurveKey> keys) =>
        keys?.Where(k => k is not null).OrderBy(k => k.Time).ToList() ?? new List<NeoCurveKey>();
}
