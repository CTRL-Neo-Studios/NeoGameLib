using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using NeoGameLib.NeoMapping.DurableSpecifications;

namespace NeoGameLib.NeoRendering.Particles;

/// <summary>
/// A color over a particle's lifetime, alpha included. Stops are blended linearly in straight alpha and the result is premultiplied for SpriteBatch.
/// </summary>
/// <remarks>
/// <para>No stops = white. Stops are sorted by Time when the gradient is made, so files can list them in any order.</para>
/// <para>Fading out is just a stop with A = 0: <c>NeoGradient.Of(new NeoColor(255, 200, 80), new NeoColor(255, 60, 0, 0))</c>.</para>
/// </remarks>
public sealed record NeoGradient(List<NeoGradientStop> Stops = null)
{
    public List<NeoGradientStop> Stops { get; init; } = Sorted(Stops);

    /// <summary>The premultiplied color at t (0-1).</summary>
    public Color Evaluate(float t)
    {
        List<NeoGradientStop> stops = Stops;
        if (stops is null || stops.Count == 0) return Color.White;
        if (t <= stops[0].Time) return Premultiply(Straight(stops[0].Color));

        for (int i = 1; i < stops.Count; i++)
        {
            NeoGradientStop b = stops[i];
            if (t > b.Time) continue;

            NeoGradientStop a = stops[i - 1];
            float span = b.Time - a.Time;
            Vector4 color = span <= 0f ? Straight(b.Color) : Vector4.Lerp(Straight(a.Color), Straight(b.Color), (t - a.Time) / span);
            return Premultiply(color);
        }

        return Premultiply(Straight(stops[^1].Color));
    }

    /// <summary>Colors spread evenly across the lifetime: the first at 0, the last at 1.</summary>
    public static NeoGradient Of(params NeoColor[] colors)
    {
        List<NeoGradientStop> stops = new(colors.Length);
        for (int i = 0; i < colors.Length; i++)
            stops.Add(new NeoGradientStop(colors.Length == 1 ? 0f : i / (float)(colors.Length - 1), colors[i]));
        return new NeoGradient(stops);
    }

    private static Vector4 Straight(NeoColor c) =>
        c is null ? Vector4.One : new Vector4(c.R, c.G, c.B, c.A) / 255f;

    private static Color Premultiply(Vector4 c) => new(c.X * c.W, c.Y * c.W, c.Z * c.W, c.W);

    private static List<NeoGradientStop> Sorted(List<NeoGradientStop> stops) =>
        stops?.Where(s => s is not null).OrderBy(s => s.Time).ToList() ?? new List<NeoGradientStop>();
}
