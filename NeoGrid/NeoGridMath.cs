using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace NeoGameLib.NeoGrid;

public static class NeoGridMath
{
    /// <summary>Right, left, down, up</summary>
    public static IReadOnlyList<Point> Four { get; } = new Point[] { new(1, 0), new(-1, 0), new(0, 1), new(0, -1) };
    /// <summary>The four sides + four diagonals.</summary>
    public static IReadOnlyList<Point> Eight { get; } = new Point[]
    {
        new(1, 0), new(-1, 0), new(0, 1), new(0, -1),
        new(1, 1), new(-1, 1), new(1, -1), new(-1, -1)
    };

    /// <summary>Steps to walk from a to b moving only sideways and up/down (Manhattan)</summary>
    public static int StepDistance(Point a, Point b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);

    /// <summary>Steps to walk from a to b when diagonal steps are allowed (Chebyshev)</summary>
    public static int DiagonalDistance(Point a, Point b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

    /// <summary>True if a and b share a row or a column.</summary>
    public static bool IsStraight(Point a, Point b) => a.X == b.X || a.Y == b.Y;

    public static Point StepTowards(Point from, Point to)
    {
        Point d = to - from;
        if (d == Point.Zero) 
            return Point.Zero;
        
        return Math.Abs(d.X) >= Math.Abs(d.Y) ? new Point(Math.Sign(d.X), 0) : new Point(0, Math.Sign(d.Y));
    }

    public static IEnumerable<Point> Around(Point cell, bool diagonals = false)
    {
        foreach (Point side in diagonals ? Eight : Four)
        {
            yield return cell + side;
        }
    }

    public static IEnumerable<Point> Line(Point from, Point step, int range)
    {
        for (int i = 1; i <= range; i++)
        {
            yield return from + new Point(step.X * i, step.Y * i);
        }
    }
}
