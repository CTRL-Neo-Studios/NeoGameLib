using System;
using Microsoft.Xna.Framework;

namespace NeoGameLib.NeoRendering.Particles;

/// <summary>
/// Where particles spawn around the emitter and which way they fly.
/// </summary>
/// <remarks>
/// <para>Angles are radians like Transform.Rotation: 0 = right, π/2 = down, -π/2 = up (y points down).</para>
/// <para>Direction is the middle of the spray and Spread is its full width: Spread = 2π (the default) sprays every way, Spread = 0 is a laser.</para>
/// <para>Point and Box particles fly in a random angle inside the spray. Circle particles also spawn at that angle, so a circle with a Spread under 2π is an arc, and they always fly outward.</para>
/// <para>Offsets follow the emitter's rotation and scale, the spray follows its rotation.</para>
/// </remarks>
public sealed record NeoEmissionShape(
    NeoEmissionShapeKind Kind = NeoEmissionShapeKind.Point,
    float Radius = 0f,
    Vector2 Size = default,
    bool Edge = false,
    float Direction = -MathF.PI / 2f,
    float Spread = MathF.Tau)
{
    /// <summary>From the emitter in every direction, or a cone when spread is smaller.</summary>
    public static NeoEmissionShape Point(float direction = -MathF.PI / 2f, float spread = MathF.Tau) =>
        new(NeoEmissionShapeKind.Point, Direction: direction, Spread: spread);

    /// <summary>A spray from the emitter: Direction ± spread / 2.</summary>
    public static NeoEmissionShape Cone(float direction, float spread) =>
        new(NeoEmissionShapeKind.Point, Direction: direction, Spread: spread);

    /// <summary>A full circle, flying outward. edge = spawn on the ring only.</summary>
    public static NeoEmissionShape Circle(float radius, bool edge = false) =>
        new(NeoEmissionShapeKind.Circle, radius, Edge: edge);

    /// <summary>Part of a circle: direction ± spread / 2, flying outward.</summary>
    public static NeoEmissionShape Arc(float radius, float direction, float spread, bool edge = true) =>
        new(NeoEmissionShapeKind.Circle, radius, Edge: edge, Direction: direction, Spread: spread);

    /// <summary>A box centred on the emitter. size is the full width/height. edge = spawn on the outline only.</summary>
    public static NeoEmissionShape Box(Vector2 size, float direction = -MathF.PI / 2f, float spread = MathF.Tau, bool edge = false) =>
        new(NeoEmissionShapeKind.Box, Size: size, Edge: edge, Direction: direction, Spread: spread);

    /// <summary>Picks a spawn offset (emitter-local, unrotated) and a flight angle.</summary>
    internal void Sample(Random random, out Vector2 offset, out float angle)
    {
        angle = Direction + (random.NextSingle() - 0.5f) * Spread;

        switch (Kind)
        {
            case NeoEmissionShapeKind.Circle:
            {
                // sqrt keeps a filled circle evenly dense instead of bunching at the center
                float distance = Edge ? Radius : Radius * MathF.Sqrt(random.NextSingle());
                offset = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * distance;
                break;
            }
            case NeoEmissionShapeKind.Box:
                offset = Edge ? BoxEdge(random) : (new Vector2(random.NextSingle(), random.NextSingle()) - new Vector2(0.5f)) * Size;
                break;
            default:
                offset = Vector2.Zero;
                break;
        }
    }

    // walks the outline by length so long sides get more particles than short ones
    private Vector2 BoxEdge(Random random)
    {
        float w = MathF.Abs(Size.X), h = MathF.Abs(Size.Y);
        float perimeter = 2f * (w + h);
        if (perimeter <= 0f) return Vector2.Zero;

        float d = random.NextSingle() * perimeter;
        Vector2 half = new(w / 2f, h / 2f);
        if (d < w) return new Vector2(d - half.X, -half.Y);
        d -= w;
        if (d < h) return new Vector2(half.X, d - half.Y);
        d -= h;
        if (d < w) return new Vector2(half.X - d, half.Y);
        d -= w;
        return new Vector2(-half.X, half.Y - d);
    }
}
