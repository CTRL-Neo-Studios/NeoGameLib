using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace NeoGameLib.NeoRendering.Particles;

/// <summary>
/// Everything that describes how an emitter spawns, moves and draws its particles. Plain data, so the same settings load from files (ParticleSpec is this plus a texture).
/// </summary>
/// <remarks>
/// <para>Units: seconds, world pixels, radians. Size is a multiplier of the frame size (the texture, or the current frame), so with no texture a particle is a Size x Size pixel square.</para>
/// <para>Settings are read every frame, so changes show up right away. One settings object can be shared by many emitters; Clone() it first if you want to change one emitter only.</para>
/// </remarks>
public class NeoParticleSettings
{
    // ---- emission ----

    /// <summary>Seconds in one cycle. Bursts are timed inside it.</summary>
    public float Duration { get; set; } = 1f;

    /// <summary>Repeat the cycle forever. False = emit for Duration, then stop.</summary>
    public bool Loop { get; set; } = true;

    public bool PlayOnAwake { get; set; } = true;

    /// <summary>Seconds before the first cycle starts.</summary>
    public float StartDelay { get; set; } = 0f;

    /// <summary>Particles per second while the emitter plays.</summary>
    public float Rate { get; set; } = 10f;

    public List<NeoParticleBurst> Bursts { get; set; } = null;

    /// <summary>Live particle cap. Spawns past it are skipped.</summary>
    public int MaxParticles { get; set; } = 500;

    /// <summary>Random seed. Null = different every run. A seed makes Restart() play the exact same effect.</summary>
    public int? Seed { get; set; } = null;

    /// <summary>Destroys the emitter's object when it finishes: stopped (or a non-looping cycle ended) and every particle is dead.</summary>
    public bool DestroyOnFinish { get; set; } = false;

    /// <summary>Time multiplier for this emitter. 0.5 = slow motion.</summary>
    public float SimulationSpeed { get; set; } = 1f;

    public NeoParticleSpace Space { get; set; } = NeoParticleSpace.World;

    // ---- spawn values ----

    public NeoEmissionShape Shape { get; set; } = new();

    /// <summary>Seconds a particle lives.</summary>
    public NeoRange Lifetime { get; set; } = 1f;

    /// <summary>Starting speed, pixels per second, along the shape's spray.</summary>
    public NeoRange Speed { get; set; } = 50f;

    public NeoRange StartSize { get; set; } = 1f;

    /// <summary>Starting rotation in radians.</summary>
    public NeoRange StartRotation { get; set; } = 0f;

    /// <summary>Spin in radians per second.</summary>
    public NeoRange AngularVelocity { get; set; } = 0f;

    // ---- movement ----

    /// <summary>Acceleration in pixels per second², y down. (0, 400) falls.</summary>
    public Vector2 Gravity { get; set; } = Vector2.Zero;

    /// <summary>Slows particles down over time. 0 = never, 1 = loses ~63% of its speed per second.</summary>
    public float Drag { get; set; } = 0f;

    /// <summary>Rotates each particle to face where it's flying, plus its own rotation. Good for streaks and sparks.</summary>
    public bool AlignToVelocity { get; set; } = false;

    // ---- over lifetime (null = no change) ----

    public NeoGradient ColorOverLifetime { get; set; } = null;
    public NeoCurve SizeOverLifetime { get; set; } = null;
    public NeoCurve SpeedOverLifetime { get; set; } = null;

    // ---- drawing ----

    public NeoParticleFrames Frames { get; set; } = null;
    public List<string> Texts { get; set; } = null;
    public NeoParticleBlend Blend { get; set; } = NeoParticleBlend.Alpha;

    /// <summary>A shallow copy: changing the copy's properties won't touch the original, but lists inside (Bursts) are shared.</summary>
    public NeoParticleSettings Clone() => (NeoParticleSettings)MemberwiseClone();
}
