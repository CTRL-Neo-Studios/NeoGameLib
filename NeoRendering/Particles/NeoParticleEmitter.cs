using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using NeoGameLib.NeoGO;
using NeoGameLib.NeoMapping.DurableSpecifications;

namespace NeoGameLib.NeoRendering.Particles;

// note to future self:
// the particle system. one emitter = one component = one pool of particles that it spawns, moves and draws by itself.
// the pool is a plain struct array sized to MaxParticles, so nothing gets allocated per particle or per frame. dead particles get compacted out in the update loop and the alive ones keep their order, otherwise particles would swap draw order and flicker when they overlap.
// it draws in the render bus' world pass, sorted together with the sprites by Depth/Order, so a particle can sit behind or in front of any sprite.
/// <summary>
/// A component that spawns, simulates and draws particles. Settings say what it does, Texture what it looks like (null = a white square).
/// </summary>
/// <remarks>
/// <para>Text particles: set Font and either Settings.Texts (random string per particle) or call EmitText("-12"). Text particles draw with the font, everything else still uses the texture.</para>
/// </remarks>
/// <remarks>
/// <para>Depth, Order and Layer work exactly like NeoSpriteRenderer's, and emitters sort together with sprites.</para>
/// <para>Particles only move while the emitter is enabled. A disabled emitter is not drawn either.</para>
/// </remarks>
public class NeoParticleEmitter : NeoComponent
{
    private struct Particle
    {
        public Vector2 Position;
        public Vector2 Velocity;
        public float Rotation;
        public float AngularVelocity;
        public float Size;
        public float Age;
        public float Lifetime;
        public int Frame;
        public string Text; // null = draw the texture
    }

    private const int MaxLoopsPerFrame = 8; // a tiny Duration with a huge frame time can't spin forever

    private readonly NeoRenderBus _bus;
    private NeoParticleSettings _settings;
    private Particle[] _particles = Array.Empty<Particle>();
    private int _alive;
    private Random _random = new();
    private bool _emitting;
    private bool _finishPending;
    private float _time; // seconds into the current cycle, negative while in StartDelay
    private float _emitDebt; // leftover fractional particles from Rate
    private int[] _burstsFired = Array.Empty<int>();

    public Texture2D Texture { get; set; }

    /// <summary>The font for text particles (Settings.Texts, EmitText). null = default texture.</summary>
    public SpriteFont Font { get; set; }

    public NeoParticleSettings Settings
    {
        get => _settings;
        set => _settings = value ?? new NeoParticleSettings();
    }

    /// <summary>Multiplies every particle's color, premultiplied like any MonoGame Color. Lower alpha fades the whole effect.</summary>
    public Color Tint { get; set; } = Color.White;

    public float Depth { get; set; }
    public int Order { get; set; }

    /// <summary>Bitmask layer for camera culling. See NeoSpriteRenderer.Layer.</summary>
    public int Layer { get; set; } = 1;

    /// <summary>Fires once when the emitter finishes: it stopped emitting (Stop, or a non-looping cycle ended) and the last particle died.</summary>
    public Action OnFinished { get; set; }

    public int AliveCount => _alive;

    /// <summary>True while the emitter spawns particles by Rate and Bursts.</summary>
    public bool IsEmitting => _emitting;

    /// <summary>True while emitting or while any particle is still alive.</summary>
    public bool IsAlive => _emitting || _alive > 0;

    public NeoParticleEmitter(NeoRenderBus bus, Texture2D? texture = null, NeoParticleSettings? settings = null)
    {
        _bus = bus;
        Texture = texture;
        Settings = settings;
    }

    public override void OnAwake()
    {
        _bus.AddEmitter(this);
        ResetRandom();
        if (_settings.PlayOnAwake) Play();
    }

    public override void OnDestroy()
    {
        _bus.RemoveEmitter(this);
    }

    /// <summary>Starts emitting from the start of the cycle (after StartDelay). Does nothing if it's already emitting. Live particles are kept.</summary>
    public void Play()
    {
        if (_emitting) return;

        _emitting = true;
        _finishPending = true;
        _time = -MathF.Max(0f, _settings.StartDelay);
        _emitDebt = 0f;
        ResetBursts();
    }

    /// <summary>Stops emitting. Live particles finish their lifetime, unless clear is true.</summary>
    public void Stop(bool clear = false)
    {
        _emitting = false;
        if (clear) Clear();
    }

    /// <summary>Removes every live particle right away.</summary>
    public void Clear()
    {
        Array.Clear(_particles, 0, _alive); // drops the text references too
        _alive = 0;
    }

    /// <summary>Clears, re-seeds the random (same Seed = same effect) and plays from the start.</summary>
    public void Restart()
    {
        Clear();
        _emitting = false;
        ResetRandom();
        Play();
    }

    /// <summary>Spawns count particles right now, whether or not the emitter is playing. Great for one-shot hits.</summary>
    public void Emit(int count)
    {
        EnsureCapacity();
        for (int i = 0; i < count; i++) Spawn();
        if (count > 0) _finishPending = true;
    }

    /// <summary>Spawns count particles that all show this text, ignoring Settings.Texts. Damage numbers, "+1", "CRIT!", etc. Needs Font.</summary>
    public void EmitText(string text, int count = 1)
    {
        EnsureCapacity();
        for (int i = 0; i < count; i++) Spawn(text);
        if (count > 0) _finishPending = true;
    }

    public override void OnUpdate(GameTime gameTime)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds * _settings.SimulationSpeed;
        EnsureCapacity();

        if (dt > 0f)
        {
            Simulate(dt);
            if (_emitting) Advance(dt);
        }

        if (_finishPending && !_emitting && _alive == 0)
        {
            _finishPending = false;
            OnFinished?.Invoke();
            if (_settings.DestroyOnFinish && IsAttached) ParentObject.DestroyToQueue();
        }
    }

    // moves the cycle clock forward, spawning by Rate and Bursts on the way
    private void Advance(float dt)
    {
        NeoParticleSettings s = _settings;
        float duration = MathF.Max(s.Duration, 0.001f);
        float start = MathF.Max(_time, 0f);
        _time += dt;
        if (_time < 0f) return; // still in StartDelay

        for (int loop = 0; loop < MaxLoopsPerFrame; loop++)
        {
            float end = MathF.Min(_time, duration);

            _emitDebt += MathF.Max(s.Rate, 0f) * (end - start);
            int count = (int)_emitDebt;
            _emitDebt -= count;
            for (int i = 0; i < count; i++) Spawn();

            FireBursts(end);

            if (_time < duration) return;
            if (!s.Loop)
            {
                _emitting = false;
                return;
            }

            _time -= duration;
            start = 0f;
            ResetBursts();
        }

        _time %= duration; // skipped some cycles on a very long frame
    }

    private void FireBursts(float cycleTime)
    {
        List<NeoParticleBurst> bursts = _settings.Bursts;
        if (bursts is null) return;
        if (_burstsFired.Length != bursts.Count) Array.Resize(ref _burstsFired, bursts.Count);

        for (int i = 0; i < bursts.Count; i++)
        {
            NeoParticleBurst burst = bursts[i];
            if (burst?.Count is null) continue;

            while (_burstsFired[i] < burst.Cycles && burst.Time + _burstsFired[i] * burst.Interval <= cycleTime)
            {
                int count = (int)MathF.Round(burst.Count.Sample(_random));
                for (int n = 0; n < count; n++) Spawn();
                _burstsFired[i]++;
            }
        }
    }

    private void Spawn(string text = null)
    {
        if (_alive >= _particles.Length) return;

        NeoParticleSettings s = _settings;
        (s.Shape ?? DefaultShape).Sample(_random, out Vector2 offset, out float angle);

        Particle p = new()
        {
            Position = offset,
            Velocity = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * Sample(s.Speed, 0f),
            Rotation = Sample(s.StartRotation, 0f),
            AngularVelocity = Sample(s.AngularVelocity, 0f),
            Size = Sample(s.StartSize, 1f),
            Lifetime = MathF.Max(Sample(s.Lifetime, 1f), 0.0001f),
        };

        if (s.Frames is { Mode: NeoParticleFrameMode.Random, Frames.Count: > 0 } frames)
            p.Frame = _random.Next(frames.Frames.Count);

        p.Text = text ?? (s.Texts is { Count: > 0 } texts ? texts[_random.Next(texts.Count)] : null);

        // world space: bake the emitter's transform in now, so the particle doesn't follow it later
        if (s.Space == NeoParticleSpace.World)
        {
            Transform t = ParentTransform;
            p.Position = t.Position + Rotate(offset * t.Scale, t.Rotation);
            p.Velocity = Rotate(p.Velocity, t.Rotation);
            if (!s.AlignToVelocity) p.Rotation += t.Rotation; // aligned particles get their angle from the (already rotated) velocity
            p.Size *= (MathF.Abs(t.Scale.X) + MathF.Abs(t.Scale.Y)) / 2f;
        }

        _particles[_alive++] = p;
    }

    private void Simulate(float dt)
    {
        NeoParticleSettings s = _settings;
        Vector2 gravity = s.Gravity * dt;
        float drag = s.Drag > 0f ? MathF.Exp(-s.Drag * dt) : 1f;
        NeoCurve speedCurve = s.SpeedOverLifetime;

        // stable compaction: survivors slide down over the dead ones, keeping their draw order
        int write = 0;
        for (int i = 0; i < _alive; i++)
        {
            Particle p = _particles[i];
            p.Age += dt;
            if (p.Age >= p.Lifetime) continue;

            p.Velocity = (p.Velocity + gravity) * drag;
            float speed = speedCurve?.Evaluate(p.Age / p.Lifetime) ?? 1f;
            p.Position += p.Velocity * speed * dt;
            p.Rotation += p.AngularVelocity * dt;

            _particles[write++] = p;
        }

        _alive = write;
    }

    /// <summary>Draws the live particles. The render bus calls this inside the world pass.</summary>
    internal void Draw(SpriteBatch spriteBatch)
    {
        if (_alive == 0) return;

        NeoParticleSettings s = _settings;
        Texture2D texture = Texture ?? _bus.GetWhitePixel();
        List<TileRect> frames = s.Frames?.Frames;
        bool hasFrames = frames is { Count: > 0 };
        bool local = s.Space == NeoParticleSpace.Local;
        bool additive = s.Blend == NeoParticleBlend.Additive;
        Vector4 tint = Tint.ToVector4();
        Transform t = ParentTransform;
        Vector2 localScale = new(MathF.Abs(t.Scale.X), MathF.Abs(t.Scale.Y));

        for (int i = 0; i < _alive; i++)
        {
            ref Particle p = ref _particles[i];
            float life = p.Age / p.Lifetime;

            bool asText = Font is not null && !string.IsNullOrEmpty(p.Text);
            Rectangle? source = null;
            Vector2 frameSize = asText ? Font.MeasureString(p.Text) : texture.Bounds.Size.ToVector2();
            if (hasFrames && !asText)
            {
                TileRect f = frames[s.Frames.FrameAt(p.Frame, p.Age, life)];
                source = new Rectangle(f.X, f.Y, f.Width, f.Height);
                frameSize = new Vector2(f.Width, f.Height);
            }

            Vector4 color = (s.ColorOverLifetime?.Evaluate(life) ?? Color.White).ToVector4() * tint;
            // the additive trick: SpriteBatch's default blend is premultiplied (src + dst * (1 - src.a)), so a premultiplied color with alpha 0 just adds onto what's behind it.
            // that keeps additive particles in the same batch as everything else, so they still sort by Depth with the sprites
            if (additive) color.W = 0f;

            float rotation = p.Rotation;
            if (s.AlignToVelocity && p.Velocity != Vector2.Zero)
                rotation += MathF.Atan2(p.Velocity.Y, p.Velocity.X);

            Vector2 position = p.Position;
            Vector2 scale = new(p.Size * (s.SizeOverLifetime?.Evaluate(life) ?? 1f));
            if (local)
            {
                position = t.Position + Rotate(position * t.Scale, t.Rotation);
                rotation += t.Rotation;
                scale *= localScale;
            }

            if (asText)
                spriteBatch.DrawString(Font, p.Text, position, new Color(color), rotation, frameSize / 2f, scale, SpriteEffects.None, Depth);
            else
                spriteBatch.Draw(texture, position, source, new Color(color), rotation, frameSize / 2f, scale, SpriteEffects.None, Depth);
        }
    }

    private static readonly NeoEmissionShape DefaultShape = new();

    private float Sample(NeoRange range, float fallback) => range?.Sample(_random) ?? fallback;

    private static Vector2 Rotate(Vector2 v, float radians)
    {
        if (radians == 0f) return v;
        float cos = MathF.Cos(radians), sin = MathF.Sin(radians);
        return new Vector2(v.X * cos - v.Y * sin, v.X * sin + v.Y * cos);
    }

    private void EnsureCapacity()
    {
        int max = Math.Max(1, _settings.MaxParticles);
        if (_particles.Length == max) return;

        Array.Resize(ref _particles, max);
        _alive = Math.Min(_alive, max);
    }

    private void ResetBursts()
    {
        int count = _settings.Bursts?.Count ?? 0;
        if (_burstsFired.Length != count) _burstsFired = new int[count];
        else Array.Clear(_burstsFired);
    }

    private void ResetRandom() => _random = _settings.Seed is int seed ? new Random(seed) : new Random();
}
