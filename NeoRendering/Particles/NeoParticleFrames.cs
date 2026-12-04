using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using NeoGameLib.NeoMapping.DurableSpecifications;
using NeoGameLib.NeoRendering.Animations;

namespace NeoGameLib.NeoRendering.Particles;

/// <summary>
/// Spritesheet frames for particles. No frames = the whole texture.
/// </summary>
/// <remarks>
/// <para>The frames are source rectangles on the emitter's texture, same as NeoAnimation frames.</para>
/// </remarks>
public sealed record NeoParticleFrames(
    List<TileRect> Frames = null,
    NeoParticleFrameMode Mode = NeoParticleFrameMode.Single,
    float FrameDuration = 0.1f)
{
    /// <summary>Takes the frames and frame duration of an animation. The animation's own Texture is not carried over, so set the emitter's Texture to that sheet.</summary>
    public static NeoParticleFrames FromAnimation(NeoAnimation animation, NeoParticleFrameMode mode = NeoParticleFrameMode.OverLifetime)
    {
        ArgumentNullException.ThrowIfNull(animation);
        List<TileRect> frames = new(animation.Frames.Count);
        foreach (Rectangle r in animation.Frames)
            frames.Add(new TileRect(r.X, r.Y, r.Width, r.Height));
        return new NeoParticleFrames(frames, mode, animation.FrameDuration);
    }

    /// <summary>Walks a grid of cells left-to-right, top-to-bottom. Same grid rules as NeoAnimation.FromGrid.</summary>
    public static NeoParticleFrames FromGrid(Point gridSize, Point cellSize, NeoParticleFrameMode mode = NeoParticleFrameMode.OverLifetime,
        float frameDuration = 0.1f, Point padding = default, Point margin = default) =>
        FromAnimation(NeoAnimation.FromGrid(gridSize, cellSize, frameDuration, padding: padding, margin: margin), mode);

    /// <summary>The frame index a particle shows. startFrame is the one picked at spawn.</summary>
    internal int FrameAt(int startFrame, float age, float t)
    {
        int count = Frames?.Count ?? 0;
        if (count <= 1) return 0;

        switch (Mode)
        {
            case NeoParticleFrameMode.Random:
                return startFrame;
            case NeoParticleFrameMode.OverLifetime:
                return Math.Clamp((int)(t * count), 0, count - 1);
            case NeoParticleFrameMode.Animate:
                return FrameDuration > 0f ? (int)(age / FrameDuration) % count : 0;
            default:
                return 0;
        }
    }
}
