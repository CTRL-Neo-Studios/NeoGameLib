using System;
using Microsoft.Xna.Framework;
using NeoGameLib.Common;
using NeoGameLib.NeoGO;

namespace NeoGameLib.NeoGrid;

// note to future self:
// "this object stands on a cell". the cell is the truth and changes the instant a move is allowed; the transform slides after it
// (unless Glide is off, then the game moves the sprite itself, e.g. with its own hop animation).
// it finds its grid lazily, the first time anything asks, because map objects get built before the grid component exists.
/// <summary>
/// Puts an object on its world's <see cref="NeoGridComponent"/>: it takes the cell under its position, moves cell by cell, and slides its transform after.
/// </summary>
/// <remarks>
/// <para><c>player.AddComponent&lt;NeoGridBody&gt;().TryStep(Direction2D.Right)</c></para>
/// <para>Solid bodies (the default) take up their cell. Non-solid ones (pickups, markers) can share a cell with anything.</para>
/// </remarks>
public class NeoGridBody : NeoComponent
{
    private NeoGridComponent _grid;
    private bool _left;
    private Vector2 _glideFrom;
    private float _glideTime;

    /// <summary>The cell the current body is on.</summary>
    public Point Cell { get; private set; }
    /// <summary>The way it last stepped (or tried to). Set it to turn without moving.</summary>
    public Direction2D Facing { get; set; } = Direction2D.Down;
    /// <summary>on true (as default) this takes up its cell making it so that nothing solid can enter it. Set at creation.</summary>
    public bool Solid { get; init; } = true;
    /// <summary>Replaces the grid's wall rule for this body only, e.g. a ghost: <c>cell => true</c>. Solid bodies still block it. null = the grid's walls.</summary>
    public Func<Point, bool> Passable { get; set; }
    /// <summary>on true (as default) the body slides its transform to its cell. on false doesn't touch the transform.</summary>
    public bool Glide { get; set; } = true;
    /// <summary>How quickly the slide eases out when <see cref="MoveTime"/> is 0.</summary>
    public float Snappiness { get; set; } = 18f;
    /// <summary>When above 0, each move slides over exactly this many seconds (smoothstep) instead of easing out.</summary>
    public float MoveTime { get; set; }
    public bool IsMoving { get; private set; }

    public Action<Point, Point> OnMoved;
    public Action<Point> OnBumped;
    public Action OnArrived;

    /// <summary>The world's grid. The first access puts the body on the cell under it and snaps it there.</summary>
    public NeoGridComponent Grid
    {
        get
        {
            if (_grid is null && !_left)
            {
                _grid = NeoGridComponent.Of(ParentWorld)
                    ?? throw new InvalidOperationException($"'{ParentObject?.Name}' has a NeoGridBody but its world has no NeoGridComponent");
                Cell = _grid.WorldToCell(ParentTransform.Position);
                _grid.Join(this);
                
                if (Glide) 
                    ParentTransform.Position = _grid.CellToWorld(Cell);
            }
            return _grid;
        }
    }

    /// <summary>The world position of the center of this body's cell.</summary>
    public Vector2 CellCenter => Grid.CellToWorld(Cell);

    public override void OnStart() => _ = Grid;

    /// <summary>Faces <paramref name="dir"/> and steps one cell that way. returns false IF the cell can't be entered</summary>
    public bool TryStep(Direction2D dir)
    {
        Facing = dir;
        return Grid.TryMove(this, Cell + dir.ToPoint());
    }

    /// <summary>step by an offset (usually one cell) and face along its longer axis.</summary>
    public bool TryStep(Point step)
    {
        if (step.TryToDirection(out Direction2D dir)) Facing = dir;
        return Grid.TryMove(this, Cell + step);
    }

    /// <summary>move to any cell it can enter, next to it or not (jumps, dashes that were checked already). Does NOT change the Facing attr</summary>
    public bool TryMoveTo(Point cell) => Grid.TryMove(this, cell);

    /// <summary>teleports straight to a cell with no slide and no move events. returns false IF the cell can't be entered.</summary>
    public bool Teleport(Point cell)
    {
        if (!Grid.CanEnter(cell, this)) return false;
        _grid.Place(this, cell);
        IsMoving = false;
        if (Glide) ParentTransform.Position = _grid.CellToWorld(cell);
        return true;
    }

    /// <summary>Takes the body off the grid right away, freeing its cell (e.g. it died and is only destroyed at the end of the frame).</summary>
    public void Leave()
    {
        _grid?.Remove(this);
        _grid = null;
        _left = true;
    }

    internal void SetCell(Point cell) => Cell = cell;

    internal void StartGlide()
    {
        _glideFrom = ParentTransform.Position;
        _glideTime = 0f;
        IsMoving = Glide;
    }

    public override void OnUpdate(GameTime gameTime)
    {
        if (!Glide || _grid is null) 
            return;

        float dt = (float) gameTime.ElapsedGameTime.TotalSeconds;
        Vector2 target = _grid.CellToWorld(Cell);

        if (MoveTime > 0f && IsMoving)
        {
            _glideTime += dt;
            float t = MathHelper.Clamp(_glideTime / MoveTime, 0f, 1f);
            ParentTransform.Position = Vector2.Lerp(_glideFrom, target, t * t * (3f - 2f * t));
        }
        else
        {
            ParentTransform.Position = Vector2.Lerp(ParentTransform.Position, target, 1f - MathF.Exp(-Snappiness * dt));
        }

        if (Vector2.DistanceSquared(ParentTransform.Position, target) < 0.25f)
        {
            ParentTransform.Position = target;
            if (IsMoving)
            {
                IsMoving = false;
                OnArrived?.Invoke();
            }
        }
    }

    public override void OnDestroy() => _grid?.Remove(this);
}
