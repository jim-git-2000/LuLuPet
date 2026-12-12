using System.Windows;
using System.Windows.Media;
using LuluPet.Core.Desktop;

namespace LuluPet.App.Services;

/// <summary>Only requests render callbacks while the window is actually walking.</summary>
internal sealed class PetMovementController(Window window, IDesktopBoundsProvider desktop) : IDisposable
{
    private const double LapSpeed = 120;
    private const double PositionEpsilon = 0.01;
    private (double X, double Y) _velocity;
    private (double X, double Y) _position;
    private MovementBounds _bounds;
    private ScreenLap? _lap;
    private TimeSpan? _lastRender;
    private bool _subscribed;

    public event Action<bool>? FacingChanged;
    public event Action? WalkFinished;
    public event Action? LapFinished;
    public bool IsOnLap => _lap is not null;
    public bool IsPositioning { get; private set; }

    private double Width => window.ActualWidth > 0 ? window.ActualWidth : window.Width;
    private double Height => window.ActualHeight > 0 ? window.ActualHeight : window.Height;

    public void BeginWalk()
    {
        if (IsOnLap) return;
        var x = Random.Shared.NextDouble() * 2 - 1;
        if (Math.Abs(x) < 0.25) x = Math.CopySign(0.25, x);
        var y = (Random.Shared.NextDouble() * 2 - 1) * 0.55;
        var speed = 22 + Random.Shared.NextDouble() * 42;
        var factor = speed / Math.Sqrt(x * x + y * y);
        _velocity = (x * factor, y * factor);
        FacingChanged?.Invoke(x < 0);
        Resume();
    }

    public bool BeginLap()
    {
        _bounds = CurrentBounds();
        _lap = ScreenLap.Create(_bounds, window.Left, window.Top);
        if (_lap is null) return false;
        Resume();
        return true;
    }

    public void Pause()
    {
        if (_subscribed) CompositionTarget.Rendering -= Render;
        _subscribed = false;
        _lastRender = null;
    }

    public void Resume()
    {
        _position = (window.Left, window.Top);
        _bounds = CurrentBounds();
        _lastRender = null;
        if (_subscribed || !window.IsVisible) return;
        CompositionTarget.Rendering += Render;
        _subscribed = true;
    }

    public void Stop()
    {
        Pause();
        _lap = null;
    }

    public void Dispose() => Stop();

    public void Clamp(double? width = null, double? height = null)
    {
        if (IsPositioning || PresentationSource.FromVisual(window)?.CompositionTarget is null) return;
        MoveTo(window.Left, window.Top, width ?? Width, height ?? Height);
    }

    public void DragTo(double left, double top) => MoveTo(left, top, Width, Height);

    private void MoveTo(double left, double top, double width, double height)
    {
        var bounds = DesktopBounds.GetNearestMovementBounds(desktop.GetScreenBounds(),
            left, top, width, height);
        _position = (bounds.ClampLeft(left), bounds.ClampTop(top));
        Place();
        if (_lap is not null && bounds != _bounds)
        {
            _lap = ScreenLap.Create(bounds, _position.X, _position.Y);
            if (_lap is null)
            {
                Pause();
                LapFinished?.Invoke();
            }
        }

        _bounds = bounds;
    }

    private MovementBounds CurrentBounds() =>
        DesktopBounds.GetNearestMovementBounds(desktop.GetScreenBounds(), window.Left, window.Top, Width, Height);

    private void Render(object? sender, EventArgs args)
    {
        if (!_subscribed || args is not RenderingEventArgs timing) return;
        var elapsed = timing.RenderingTime - (_lastRender ?? timing.RenderingTime);
        _lastRender = timing.RenderingTime;
        if (elapsed <= TimeSpan.Zero) return;

        // A resume or a blocked UI thread must not teleport the pet across a monitor.
        var seconds = Math.Min(0.05, elapsed.TotalSeconds);
        if (_lap is { } lap)
        {
            var previousX = _position.X;
            lap.Advance(LapSpeed * seconds);
            _position = lap.Position;
            if (_position.X != previousX) FacingChanged?.Invoke(_position.X < previousX);
            Place();
            if (lap.IsComplete)
            {
                Stop();
                LapFinished?.Invoke();
            }

            return;
        }

        var x = _position.X + _velocity.X * seconds;
        var y = _position.Y + _velocity.Y * seconds;
        _position = (_bounds.ClampLeft(x), _bounds.ClampTop(y));
        Place();
        if (!_bounds.Contains(x, y))
        {
            Stop();
            WalkFinished?.Invoke();
        }
    }

    private void Place()
    {
        // Retain fractional coordinates even when the native window moves by whole device pixels.
        try
        {
            IsPositioning = true;
            if (Math.Abs(_position.X - window.Left) >= PositionEpsilon) window.Left = _position.X;
            if (Math.Abs(_position.Y - window.Top) >= PositionEpsilon) window.Top = _position.Y;
        }
        finally
        {
            IsPositioning = false;
        }
    }
}
