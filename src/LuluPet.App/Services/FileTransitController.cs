using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using LuluPet.App.Controls;

namespace LuluPet.App.Services;

internal sealed class FileTransitController
{
    private readonly HashSet<Task> _writes = [];
    private FileTransitBubblePanel? _panel;
    private string? _folder;
    private int _version;
    private bool _closing;

    public FileTransitBubblePanel CreatePanel(string folder, Action close)
    {
        var service = new FileTransitService(folder);
        var panel = new FileTransitBubblePanel();
        _panel = panel;
        _folder = service.FolderPath;
        panel.CloseRequested += (_, _) => close();
        panel.OpenFolderRequested += async (_, _) => await Guard(panel, "打开文件夹失败", async () =>
        {
            service.OpenFolder();
            await Refresh(service);
        });
        panel.FileOpenRequested += async (_, path) => await Guard(panel, "打开失败", () =>
        {
            service.OpenFile(path);
            return Task.CompletedTask;
        });
        panel.FileCopyRequested += async (_, path) => await Guard(panel, "复制失败", async () =>
        {
            if (!File.Exists(path))
            {
                panel.SetStatus("文件不存在");
                return;
            }

            await ClipboardService.SetFileCopyAsync(path);
            panel.SetStatus("已复制文件");
        });
        panel.FilesDropped += (_, paths) => Track(panel, service, paths);
        panel.PasteRequested += (_, _) => Track(panel, service, null);
        _ = Guard(panel, "读取中转站失败", () => Refresh(service));
        return panel;
    }

    public void DetachPanel()
    {
        _panel = null;
        _folder = null;
        _version++;
    }

    private async void Track(FileTransitBubblePanel panel, FileTransitService service, IReadOnlyList<string>? files)
    {
        if (_closing) return;
        var write = Guard(panel, "暂存失败", () => AddAsync(panel, service, files));
        _writes.Add(write);
        try { await write; }
        finally { _writes.Remove(write); }
    }

    public Task CompleteWritesAsync()
    {
        _closing = true;
        return Task.WhenAll(_writes.ToArray());
    }

    private async Task AddAsync(FileTransitBubblePanel panel, FileTransitService service,
        IReadOnlyList<string>? files)
    {
        panel.SetStatus("正在暂存…");
        var paths = files ?? await ClipboardService.GetFileDropListAsync();
        string message;
        if (paths.Count > 0)
        {
            var count = await Task.Run(() => service.AddFiles(paths));
            message = count > 0 ? $"已暂存 {count} 个文件" : "未发现可暂存的文件";
        }
        else
        {
            var image = await ClipboardService.GetImagePngBytesAsync();
            if (image.IsEmpty)
            {
                panel.SetStatus("剪切板没有可暂存内容");
                return;
            }

            var fileName = $"clipboard-image-{DateTime.Now:yyyyMMdd-HHmmss}.png";
            await Task.Run(() => service.AddFileBytes(fileName, image));
            message = "已粘贴剪切板图片";
        }

        await Refresh(service, message);
    }

    private async Task Refresh(FileTransitService service, string? message = null)
    {
        // A large copy may finish after the panel was closed or reopened on another folder.
        if (_closing || _panel is not { } panel
            || !string.Equals(_folder, service.FolderPath, StringComparison.OrdinalIgnoreCase)) return;
        var revision = ++_version;
        var snapshot = await Task.Run(service.LoadSnapshot);
        if (_closing || revision != _version) return;
        panel.ApplySnapshot(snapshot);
        if (message is not null) panel.SetStatus(message);
    }

    private static async Task Guard(FileTransitBubblePanel panel, string failure, Func<Task> operation)
    {
        try
        {
            await operation();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException
            or ArgumentException or NotSupportedException or ExternalException or System.Security.SecurityException)
        {
            Debug.WriteLine($"File transit: {ex.Message}");
            panel.SetStatus(failure);
        }
    }
}
