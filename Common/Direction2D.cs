using System;
using Microsoft.Xna.Framework;

namespace NeoGameLib.Common;

public enum Direction2D
{
    Left,
    Right,
    Up,
    Down
}

// note to future self:
// small extended functional math for the enum. you could use it with things like NeoSpriteRenderer.IsOverWindowBounds
public static class Direction2DExtensions
{
    public static Vector2 ToVector2(this Direction2D dir)
    {
        return dir switch
        {
            Direction2D.Left => new(-1, 0),
            Direction2D.Right => new(1, 0),
            Direction2D.Up => new(0, -1),
            Direction2D.Down => new(0, 1),
            _ => Vector2.Zero
        };
    }

    public static Direction2D Invert(this Direction2D dir)
    {
        return dir switch
        {
            Direction2D.Left => Direction2D.Right,
            Direction2D.Right => Direction2D.Left,
            Direction2D.Up => Direction2D.Down,
            Direction2D.Down => Direction2D.Up,
            _ => dir
        };
    }

    /// <summary>The one-cell step for a direction on a grid, e.g. Right = (1, 0). y is down, so Up = (0, -1).</summary>
    public static Point ToPoint(this Direction2D dir)
    {
        return dir switch
        {
            Direction2D.Left => new(-1, 0),
            Direction2D.Right => new(1, 0),
            Direction2D.Up => new(0, -1),
            Direction2D.Down => new(0, 1),
            _ => Point.Zero
        };
    }

    /// <summary>The direction of a step, by whichever axis is longer (ties go horizontal). False for (0, 0).</summary>
    public static bool TryToDirection(this Point step, out Direction2D dir)
    {
        dir = Direction2D.Right;
        if (step == Point.Zero) return false;

        if (Math.Abs(step.X) >= Math.Abs(step.Y)) dir = step.X > 0 ? Direction2D.Right : Direction2D.Left;
        else dir = step.Y > 0 ? Direction2D.Down : Direction2D.Up;
        return true;
    }
}
