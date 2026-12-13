using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LuluPet.Core.Animation;
using Color = System.Windows.Media.Color;
using Pen = System.Windows.Media.Pen;
using Point = System.Windows.Point;

namespace LuluPet.App.Services;

internal sealed class PetTextureStore
{
    // Only the active action and the previous one are kept. An ordinary return to idle needs no I/O.
    private readonly string _directory = Path.Combine(AppContext.BaseDirectory, "Assets", "pet");
    private SpriteSet? _current;
    private SpriteSet? _previous;

    public SpriteSet Load(PetMotion motion)
    {
        if (_current?.Motion == motion) return _current;
        if (_previous?.Motion == motion)
        {
            (_current, _previous) = (_previous, _current);
            return _current;
        }

        var sources = new Dictionary<string, BitmapSource?>();
        var layers = new List<(PetLayer Layer, BitmapSource Bitmap)>(motion.Layers.Count);
        foreach (var layer in motion.Layers)
        {
            if (layer.Texture is null)
            {
                layers.Add((layer, CreateBubble()));
                continue;
            }

            // Idle and eat share the same expression, including its two rasterized masks.
            if (_current?.Find(layer) is { } shared)
            {
                layers.Add((layer, shared));
                continue;
            }

            if (!sources.TryGetValue(layer.Texture, out var source))
            {
                try
                {
                    source = LoadPng(Path.Combine(_directory, layer.Texture));
                    if (layer.SourceSize != (source.PixelWidth, source.PixelHeight))
                        throw new InvalidDataException($"Invalid sprite dimensions: {layer.Texture}");
                }
                catch (Exception error) when (layer.IsExpression && IsLoadError(error))
                {
                    Debug.WriteLine($"Skipping {layer.Part}: {error.Message}");
                    source = null;
                }
                sources.Add(layer.Texture, source);
            }
            if (source is null) continue;

            if (layer.Width != source.PixelWidth || layer.Height != source.PixelHeight)
            {
                source = new CroppedBitmap(source, new Int32Rect(layer.X, layer.Y, layer.Width, layer.Height));
                source.Freeze();
            }

            layers.Add((layer, layer.Mask is { } mask ? ClipEyelids(source, mask) : source));
        }

        _previous = _current?.Motion.Character == motion.Character ? _current : null;
        _current = new SpriteSet(motion, layers);
        return _current;
    }

    public void Trim() => _previous = null;

    public static bool IsLoadError(Exception error) => error is IOException or InvalidDataException
        or UnauthorizedAccessException or ArgumentException or NotSupportedException
        or InvalidOperationException or FormatException or COMException;

    private static BitmapSource LoadPng(string path)
    {
        using var stream = File.OpenRead(path);
        var png = new PngBitmapDecoder(stream, BitmapCreateOptions.IgnoreColorProfile,
            BitmapCacheOption.OnLoad).Frames[0];
        var source = new FormatConvertedBitmap(png, PixelFormats.Pbgra32, null, 0);
        source.Freeze();
        return source;
    }

    private static BitmapSource ClipEyelids(BitmapSource source, EyelidMask mask)
    {
        var visual = new DrawingVisual();
        using (var drawing = visual.RenderOpen())
        {
            var clip = new GeometryGroup();
            clip.Children.Add(new EllipseGeometry(new Point(mask.LeftEyeX, mask.Y), mask.RadiusX, mask.RadiusY));
            clip.Children.Add(new EllipseGeometry(new Point(mask.RightEyeX, mask.Y), mask.RadiusX, mask.RadiusY));
            drawing.PushClip(clip);
            drawing.DrawImage(source, new Rect(0, 0, source.PixelWidth, source.PixelHeight));
            drawing.Pop();
        }

        return Rasterize(visual, source.PixelWidth, source.PixelHeight);
    }

    private static BitmapSource CreateBubble()
    {
        var visual = new DrawingVisual();
        using (var drawing = visual.RenderOpen())
        {
            var fill = new RadialGradientBrush(Color.FromArgb(24, 230, 236, 255),
                Color.FromArgb(110, 201, 211, 255));
            var rim = new Pen(new SolidColorBrush(Color.FromArgb(185, 214, 225, 255)), 1.4);
            drawing.DrawEllipse(fill, rim, new Point(36, 36), 31, 31);
            var shine = new Pen(new SolidColorBrush(Color.FromArgb(225, 255, 255, 255)), 2.4)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round
            };
            drawing.DrawGeometry(null, shine, Geometry.Parse("M 14,27 Q 19,15 33,13"));
            drawing.DrawEllipse(shine.Brush, null, new Point(26, 22), 2.4, 1.8);
        }

        return Rasterize(visual, 72, 72);
    }

    private static BitmapSource Rasterize(DrawingVisual visual, int width, int height)
    {
        var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        bitmap.Freeze();
        return bitmap;
    }

    internal sealed record SpriteSet(PetMotion Motion,
        IReadOnlyList<(PetLayer Layer, BitmapSource Bitmap)> Layers)
    {
        public BitmapSource? Find(PetLayer requested)
        {
            foreach (var (layer, bitmap) in Layers)
                if (layer == requested) return bitmap;
            return null;
        }
    }
}
