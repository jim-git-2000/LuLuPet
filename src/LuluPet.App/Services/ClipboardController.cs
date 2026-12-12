using System.Diagnostics;
using System.Runtime.InteropServices;
using LuluPet.App.Controls;
using LuluPet.Core.Clipboard;
using LuluPet.Core.Storage;

namespace LuluPet.App.Services;

internal sealed class ClipboardController : IDisposable
{
    private readonly ClipboardMonitor _monitor = new();
    private readonly ClipboardHistory _history;
    private readonly BackgroundWriter<IReadOnlyList<ClipboardHistoryItem>> _writes;
    private ClipboardBubblePanel? _panel;

    public ClipboardController(int capacity)
    {
        var store = new ClipboardHistoryStore(LuluPetDataPaths.GetDefaultClipboardHistoryPath());
        _history = new ClipboardHistory(capacity);
        _history.ReplaceWith(store.Load());
        _writes = new BackgroundWriter<IReadOnlyList<ClipboardHistoryItem>>(store.Save, latestOnly: true);
        _monitor.TextChanged += OnTextChanged;
    }

    public void Start(nint hwnd) => _monitor.Start(hwnd);

    public ClipboardBubblePanel CreatePanel(Action close)
    {
        var panel = new ClipboardBubblePanel();
        panel.ApplyHistory(_history.Snapshot(), _history.Capacity);
        panel.CloseRequested += (_, _) => close();
        panel.TextSelected += async (_, text) =>
        {
            try
            {
                await ClipboardService.SetTextAsync(text);
                panel.SetStatus("已复制到剪切板");
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or ExternalException)
            {
                Debug.WriteLine($"Failed to copy history: {ex.Message}");
                panel.SetStatus("复制失败");
            }
        };
        if (_writes.LastError is not null) panel.SetStatus("上次历史保存失败");
        return _panel = panel;
    }

    public void DetachPanel() => _panel = null;

    private void OnTextChanged(object? sender, string text)
    {
        if (!_history.AddText(text, DateTimeOffset.Now)) return;
        var snapshot = _history.Snapshot();
        _panel?.ApplyHistory(snapshot, _history.Capacity);
        _writes.Enqueue(snapshot);
    }

    public void Dispose()
    {
        _monitor.Dispose();
        _writes.Dispose();
    }
}
