using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LuluPet.App.Controls;
using LuluPet.Core.Animation;
using LuluPet.Win32.Composition;

internal static class Program
{
    [STAThread]
    private static int Main()
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Startup += async (_, _) =>
        {
            try
            {
                VerifyNativeLibrary();
                await Exercise("wpf");
                await Exercise("warp");
                app.Shutdown(0);
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error);
                app.Shutdown(1);
            }
        };
        return app.Run();
    }

    private static void VerifyNativeLibrary()
    {
        var library = NativeLibrary.Load(Path.Combine(AppContext.BaseDirectory, "LuluPet.Composition.dll"));
        try
        {
            foreach (var name in new[] { "CreateScene", "ClearLayers", "AddLayer", "PresentScene", "IsSceneValid", "DestroyScene" })
                NativeLibrary.GetExport(library, name);
        }
        finally
        {
            NativeLibrary.Free(library);
        }
    }

    private static void VerifyWpfPixels(PetSprite sprite)
    {
        // Rendering the WPF tree cannot capture a separate DirectComposition target.
        const int width = 340;
        const int height = 390;
        var snapshot = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        snapshot.Render(sprite);
        var pixels = new byte[width * height * 4];
        snapshot.CopyPixels(pixels, width * 4, 0);
        var solid = 0;
        var transparent = 0;
        for (var alpha = 3; alpha < pixels.Length; alpha += 4)
        {
            if (pixels[alpha] >= 240) solid++;
            else if (pixels[alpha] == 0) transparent++;
        }
        if (solid < 1000 || transparent < width * height / 3)
            throw new InvalidOperationException($"Invalid WPF pixels for {sprite.Motion?.Action}: {solid} solid, {transparent} transparent.");
    }

    // No MainWindow, clipboard access, tray icon, registry access or writes to the user's data.
    private static async Task Exercise(string renderer)
    {
        Environment.SetEnvironmentVariable("LULUPET_RENDERER", renderer);
        using var sprite = new PetSprite { Width = 300, Height = 300 };
        var window = new Window
        {
            AllowsTransparency = true,
            WindowStyle = WindowStyle.None,
            Background = System.Windows.Media.Brushes.Transparent,
            ShowInTaskbar = false,
            Width = 340,
            Height = 390,
            Content = sprite
        };

        window.Show();
        try
        {
            await Task.Delay(100);
            var native = renderer == "warp";
            if (native && !sprite.UsesCompositor)
            {
                // Non-interactive Windows sessions can have no desktop compositor.
                var handle = new System.Windows.Interop.WindowInteropHelper(window).Handle;
                using var probe = PetComposition.TryCreate(handle);
                if (probe is null)
                {
                    Console.WriteLine("::warning::DirectComposition target unavailable. WARP check skipped.");
                    return;
                }
                throw new InvalidOperationException("PetSprite failed to initialize DirectComposition.");
            }

            foreach (var character in Enum.GetValues<PetCharacter>())
            foreach (var action in Enum.GetValues<PetAction>())
            {
                if (!sprite.TryPlay(action, character)) throw new InvalidOperationException($"Missing action {action}");
                sprite.SetFacing((int)action % 2 == 0);
                sprite.Width = sprite.Height = (int)action % 2 == 0 ? 210 : 300;
                await Task.Delay(100);
                sprite.CheckDevice();
                if (sprite.Motion?.Character != character || sprite.Motion.Action != action || sprite.UsesCompositor != native)
                    throw new InvalidOperationException($"Playback failed for {action} on {renderer}.");
                if (!native) VerifyWpfPixels(sprite);
            }

            window.Hide();
            if (sprite.UsesCompositor) throw new InvalidOperationException("Hidden sprite retained the scene.");
            window.Show();
            await Task.Delay(100);
            if (sprite.UsesCompositor != native) throw new InvalidOperationException("Renderer did not resume.");
            Console.WriteLine($"{renderer}: all actions, resize, mirror, hide/show OK.");
        }
        finally
        {
            window.Close();
        }
    }
}
