namespace LuluPet.Core.Desktop;

/// <summary>Approach the nearest edge and follow the perimeter clockwise back to that point.</summary>
public sealed class ScreenLap
{
    private readonly (double X, double Y)[] _targets;
    private int _next;

    private ScreenLap(double x, double y, (double X, double Y)[] targets)
    {
        Position = (x, y);
        _targets = targets;
        Advance(0);
    }

    public (double X, double Y) Position { get; private set; }
    public bool IsComplete => _next == _targets.Length;

    public static ScreenLap? Create(MovementBounds bounds, double left, double top)
    {
        var (l, t, r, b) = bounds;
        if (r <= l || b <= t) return null;

        var x = bounds.ClampLeft(left);
        var y = bounds.ClampTop(top);
        (double X, double Y)[] entryPoints = [(l, y), (x, t), (r, y), (x, b)];
        (double X, double Y)[] corners = [(l, t), (r, t), (r, b), (l, b)];
        var distances = new[] { x - l, y - t, r - x, b - y };
        var edge = Array.IndexOf(distances, distances.Min());
        var targets = new (double X, double Y)[6];
        targets[0] = targets[^1] = entryPoints[edge];
        for (var i = 0; i < 4; i++)
        {
            targets[i + 1] = corners[(edge + i) % 4];
        }

        return new ScreenLap(x, y, targets);
    }

    public void Advance(double distance)
    {
        if (!double.IsFinite(distance) || distance < 0) return;
        while (!IsComplete)
        {
            var target = _targets[_next];
            var dx = target.X - Position.X;
            var dy = target.Y - Position.Y;
            // Each segment is axis-aligned. Spend any remaining distance beyond the corner.
            var remaining = Math.Abs(dx) + Math.Abs(dy);
            if (remaining > distance)
            {
                Position = (Position.X + Math.Sign(dx) * distance, Position.Y + Math.Sign(dy) * distance);
                return;
            }

            Position = target;
            _next++;
            distance -= remaining;
        }
    }
}
