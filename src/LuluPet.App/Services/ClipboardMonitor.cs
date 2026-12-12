using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Threading;
using LuluPet.Win32;
using WpfClipboard = System.Windows.Clipboard;
using TextFormat = System.Windows.TextDataFormat;

namespace LuluPet.App.Services;

internal sealed class ClipboardMonitor : IDisposable
{
    private readonly DispatcherTimer _timer = new(DispatcherPriority.Background);
    private HwndSource? _source;
    private bool _registered;
    private uint _lastSequence;
    private int _retries;

    public event EventHandler<string>? TextChanged;

    public void Start(nint hwnd)
    {
        if (_source is not null || hwnd == 0) return;
        _source = HwndSource.FromHwnd(hwnd);
        if (_source is null) return;

        _registered = NativeMethods.AddClipboardFormatListener(hwnd);
        if (_registered) _source.AddHook(WndProc);
        _timer.Tick += Capture;
        Schedule(TimeSpan.FromMilliseconds(1));
    }

    private nint WndProc(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        if (msg == NativeMethods.WmClipboardUpdate)
        {
            // Leave the window procedure before calling into another clipboard owner.
            _retries = 0;
            Schedule(TimeSpan.FromMilliseconds(1));
        }
        return 0;
    }

    private void Schedule(TimeSpan delay)
    {
        _timer.Stop();
        _timer.Interval = delay;
        _timer.Start();
    }

    private void Capture(object? sender, EventArgs e)
    {
        _timer.Stop();
        if (_source is null) return;
        if (!_registered) Schedule(TimeSpan.FromSeconds(1));
        var sequence = NativeMethods.GetClipboardSequenceNumber();
        if (sequence != 0 && sequence == _lastSequence) return;

        string? text;
        try
        {
            text = WpfClipboard.ContainsText(TextFormat.UnicodeText)
                ? WpfClipboard.GetText(TextFormat.UnicodeText) : null;
        }
        catch (Exception ex) when (ex is ExternalException or InvalidOperationException)
        {
            Debug.WriteLine($"Clipboard unavailable: {ex.Message}");
            if (_retries++ < 5) Schedule(TimeSpan.FromMilliseconds(25));
            return;
        }

        _retries = 0;
        _lastSequence = sequence;
        if (!string.IsNullOrWhiteSpace(text)) TextChanged?.Invoke(this, text);
    }

    public void Dispose()
    {
        _timer.Stop();
        _timer.Tick -= Capture;
        if (_registered && _source is { } source)
        {
            source.RemoveHook(WndProc);
            NativeMethods.RemoveClipboardFormatListener(source.Handle);
        }
        _source = null;
        _registered = false;
    }
}
