namespace NeoGameLib.NeoRendering.Particles;

public enum NeoParticleFrameMode
{
    /// <summary>Every particle shows the first frame.</summary>
    Single,
    /// <summary>Each particle picks one random frame when it spawns and keeps it.</summary>
    Random,
    /// <summary>The frames are spread over the particle's lifetime: first frame at birth, last frame at death, whatever the lifetime is.</summary>
    OverLifetime,
    /// <summary>Plays the frames at FrameDuration seconds each and loops, like a looping NeoAnimation.</summary>
    Animate,
}