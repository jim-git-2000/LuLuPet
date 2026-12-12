using System.Diagnostics;
using System.Runtime.InteropServices;
using LuluPet.Core.Animation;
using Microsoft.Win32.SafeHandles;

namespace LuluPet.Win32.Composition;

/// <summary>Window-bound compositor with a software device for systems without a hardware adapter.</summary>
public sealed class PetComposition : SafeHandleZeroOrMinusOneIsInvalid
{
    private const string Library = "LuluPet.Composition.dll";
    private const DllImportSearchPath LibraryPath =
        DllImportSearchPath.ApplicationDirectory | DllImportSearchPath.System32;

    private PetComposition() : base(ownsHandle: true) { }

    public bool UsesWarp { get; private set; }

    public static PetComposition? TryCreate(nint hwnd)
    {
        var renderer = Environment.GetEnvironmentVariable("LULUPET_RENDERER");
        if (!OperatingSystem.IsWindows() || !Environment.Is64BitProcess || hwnd == 0
            || string.Equals(renderer, "wpf", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        try
        {
            if (!string.Equals(renderer, "warp", StringComparison.OrdinalIgnoreCase)
                && CreateDevice(hwnd, software: false) is { } hardware) return hardware;
            return CreateDevice(hwnd, software: true);
        }
        catch (Exception exception) when (exception is DllNotFoundException or BadImageFormatException
            or EntryPointNotFoundException)
        {
            Debug.WriteLine(exception.Message);
        }

        return null;
    }

    private static PetComposition? CreateDevice(nint hwnd, bool software)
    {
        var result = CreateScene(hwnd, software, out var scene);
        if (result >= 0 && !scene.IsInvalid)
        {
            scene.UsesWarp = software;
            return scene;
        }

        scene.Dispose();
        Debug.WriteLine($"DirectComposition unavailable (0x{result:X8}).");
        return null;
    }

    public bool IsValid => IsSceneValid(this);

    public void BeginUpdate() => Check(ClearLayers(this));

    public void Upload(PetMotion motion, PetLayer layer, byte[] premultipliedBgra)
    {
        if (layer.Width is < 1 or > PetMotion.Canvas || layer.Height is < 1 or > PetMotion.Canvas
            || premultipliedBgra.Length < layer.Width * layer.Height * 4)
        {
            throw new ArgumentException("Invalid layer dimensions or buffer length.", nameof(layer));
        }

        var track = motion.CreateTrack(layer);
        Check(AddLayer(this, premultipliedBgra, layer.Width, layer.Height,
            track, track.Length, motion.Duration.TotalSeconds));
    }

    public void Present(float x, float y, float scaleX, float scaleY, float opacity) =>
        Check(PresentScene(this, x, y, scaleX, scaleY, opacity));

    private static void Check(int result)
    {
        if (result < 0) throw new COMException("DirectComposition operation failed.", result);
    }

    protected override bool ReleaseHandle()
    {
        DestroyScene(handle);
        return true;
    }

    [DllImport(Library), DefaultDllImportSearchPaths(LibraryPath)]
    private static extern int CreateScene(nint hwnd, [MarshalAs(UnmanagedType.Bool)] bool software, out PetComposition scene);

    [DllImport(Library), DefaultDllImportSearchPaths(LibraryPath)]
    private static extern int ClearLayers(PetComposition scene);

    [DllImport(Library), DefaultDllImportSearchPaths(LibraryPath)]
    private static extern int AddLayer(PetComposition scene, [In] byte[] pixels, int width, int height,
        [In] LayerPose[] track, int count, double seconds);

    [DllImport(Library), DefaultDllImportSearchPaths(LibraryPath)]
    private static extern int PresentScene(PetComposition scene, float x, float y,
        float scaleX, float scaleY, float opacity);

    [DllImport(Library), DefaultDllImportSearchPaths(LibraryPath)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsSceneValid(PetComposition scene);

    [DllImport(Library), DefaultDllImportSearchPaths(LibraryPath)]
    private static extern void DestroyScene(nint scene);
}
