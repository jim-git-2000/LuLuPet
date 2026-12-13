using System.Buffers;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using LuluPet.App.Services;
using LuluPet.Core.Animation;
using LuluPet.Win32.Composition;

namespace LuluPet.App.Controls;

/// <summary>Retained pet visuals. Only the compatibility renderer needs a frame callback.</summary>
public sealed class PetSprite : FrameworkElement, IDisposable
{
    private readonly PetTextureStore _textures = new();
    private readonly ContainerVisual _root = new();
    private readonly MatrixTransform _placement = new();
    private readonly Stopwatch _elapsed = new();
    private readonly List<(PetLayer Layer, DrawingVisual Visual, MatrixTransform Transform)> _parts = [];
    private PetTextureStore.SpriteSet? _sprites;
    private PetComposition? _scene;
    private bool _mirror;
    private bool _running;
    private bool _fallback;
    private bool _disposed;
    private TimeSpan? _lastRender;

    public PetSprite()
    {
        _root.Transform = _placement;
        AddVisualChild(_root);
        Loaded += (_, _) => Start();
        Unloaded += (_, _) => Pause();
        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible) Start();
            else Pause();
        };
    }

    protected override int VisualChildrenCount => 1;
    protected override Visual GetVisualChild(int index) =>
        index == 0 ? _root : throw new ArgumentOutOfRangeException(nameof(index));

    public PetMotion? Motion => _sprites?.Motion;
    public bool UsesCompositor => _scene is not null;
    public string Renderer => _scene is null ? "WPF" : _scene.UsesWarp ? "DirectComposition-WARP" : "DirectComposition";
    public event Action? RendererChanged;

    public bool IsMirrored => _mirror;

    public bool TryPlay(PetAction action, PetCharacter character = PetCharacter.Lulu)
    {
        if (_disposed || !Enum.IsDefined(action)) return false;
        try
        {
            _sprites = _textures.Load(PetMotion.For(action, character));
        }
        catch (Exception ex) when (PetTextureStore.IsLoadError(ex))
        {
            Debug.WriteLine($"Cannot load {action}: {ex.Message}");
            return false;
        }

        _elapsed.Reset();
        if (_running) _elapsed.Start();
        _root.Children.Clear();
        _parts.Clear();
        foreach (var (layer, bitmap) in _sprites.Layers)
        {
            var transform = new MatrixTransform();
            var visual = new DrawingVisual { Transform = transform };
            using (var drawing = visual.RenderOpen())
            {
                drawing.DrawImage(bitmap, new Rect(0, 0, layer.Width, layer.Height));
            }

            _root.Children.Add(visual);
            _parts.Add((layer, visual, transform));
        }

        ApplyPose(TimeSpan.Zero);
        if (_running) Upload();
        return true;
    }

    public void SetFacing(bool left)
    {
        if (left == _mirror) return;
        _mirror = left;
        RefreshPlacement();
    }

    public void RefreshPlacement()
    {
        var sx = ActualWidth / PetMotion.Canvas;
        var sy = ActualHeight / PetMotion.Canvas;
        if (sx <= 0 || sy <= 0) return;
        var dx = _mirror ? ActualWidth : 0;
        if (_mirror) sx = -sx;
        _placement.Matrix = new Matrix(sx, 0, 0, sy, dx, 0);
        if (_scene is null || Window.GetWindow(this) is not { } window) return;

        var origin = TranslatePoint(new System.Windows.Point(dx, 0), window);
        var dpi = VisualTreeHelper.GetDpi(this);
        try
        {
            _scene.Present((float)(origin.X * dpi.DpiScaleX), (float)(origin.Y * dpi.DpiScaleY),
                (float)(sx * dpi.DpiScaleX), (float)(sy * dpi.DpiScaleY), (float)window.Opacity);
        }
        catch (Exception ex) when (ex is COMException or ArgumentException or InvalidOperationException)
        {
            UseWpf(ex);
        }
    }

    public void CheckDevice()
    {
        if (_scene is { IsValid: false }) UseWpf();
    }

    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        RefreshPlacement();
    }

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        RefreshPlacement();
    }

    private void Start()
    {
        if (_disposed || _running || !IsLoaded || !IsVisible || Window.GetWindow(this) is not { } window)
            return;

        _running = true;
        _elapsed.Restart();
        _scene = PetComposition.TryCreate(new WindowInteropHelper(window).Handle);
        Upload();
        if (_scene is not null) RendererChanged?.Invoke();
    }

    private void Upload()
    {
        if (_sprites is null) return;
        if (_scene is null)
        {
            UseWpf();
            return;
        }

        var buffer = ArrayPool<byte>.Shared.Rent(PetMotion.Canvas * PetMotion.Canvas * 4);
        try
        {
            _scene.BeginUpdate();
            foreach (var (layer, bitmap) in _sprites.Layers)
            {
                bitmap.CopyPixels(buffer, layer.Width * 4, 0);
                _scene.Upload(_sprites.Motion, layer, buffer);
            }

            // Transparent pixels on a layered HWND pass input through. Keep a faint, static
            // silhouette underneath the compositor for hit testing without redrawing it.
            _root.Opacity = 0.01;
            RefreshPlacement();
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException
            or ExternalException or NotSupportedException)
        {
            UseWpf(ex);
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    private void UseWpf(Exception? error = null)
    {
        if (error is not null) Debug.WriteLine($"Using WPF animation: {error.Message}");
        _scene?.Dispose();
        _scene = null;
        _root.Opacity = 1;
        if (_fallback || !_running) return;
        _fallback = true;
        RefreshPlacement();
        CompositionTarget.Rendering += Render;
        RendererChanged?.Invoke();
    }

    private void Render(object? sender, EventArgs args)
    {
        if (args is RenderingEventArgs timing)
        {
            if (_lastRender == timing.RenderingTime) return;
            _lastRender = timing.RenderingTime;
        }
        ApplyPose(_elapsed.Elapsed);
    }

    private void ApplyPose(TimeSpan elapsed)
    {
        if (_sprites is null) return;
        foreach (var (layer, visual, transform) in _parts)
        {
            var pose = _sprites.Motion.Sample(layer, elapsed);
            if (visual.Opacity != pose.Opacity) visual.Opacity = pose.Opacity;
            if (pose.Opacity <= 0) continue;
            var m = pose.Transform;
            transform.Matrix = new Matrix(m.M11, m.M12, m.M21, m.M22, m.M31, m.M32);
        }
    }

    private void Pause()
    {
        if (!_running) return;
        _running = false;
        _elapsed.Stop();
        if (_fallback) CompositionTarget.Rendering -= Render;
        _fallback = false;
        _lastRender = null;
        _scene?.Dispose();
        _scene = null;
        _textures.Trim();
    }

    public void Dispose()
    {
        _disposed = true;
        Pause();
    }
}
