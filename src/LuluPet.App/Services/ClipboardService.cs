using System.Collections.Specialized;
using System.Diagnostics;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Media.Imaging;
using Forms = System.Windows.Forms;
using WpfClipboard = System.Windows.Clipboard;
using WpfTextDataFormat = System.Windows.TextDataFormat;

namespace LuluPet.App.Services;

internal static class ClipboardService
{
    private const int MaxAttempts = 6;
    private const int RetryDelayMilliseconds = 25;

    public static Task SetTextAsync(string text)
    {
        return WriteClipboardWithRetryAsync(() => WpfClipboard.SetText(text, WpfTextDataFormat.UnicodeText));
    }

    public static async Task<IReadOnlyList<string>> GetFileDropListAsync()
    {
        try
        {
            return await ReadClipboardWithRetryAsync(ReadWpfClipboardFileDropList);
        }
        catch (Exception exception) when (exception is ExternalException or InvalidOperationException)
        {
            return await ReadClipboardWithRetryAsync(ReadFormsClipboardFileDropList);
        }
    }

    private static IReadOnlyList<string> ReadWpfClipboardFileDropList()
    {
        return WpfClipboard.ContainsFileDropList()
            ? NormalizeClipboardFileDropList(WpfClipboard.GetFileDropList())
            : Array.Empty<string>();
    }

    private static IReadOnlyList<string> ReadFormsClipboardFileDropList()
    {
        return Forms.Clipboard.ContainsFileDropList()
            ? NormalizeClipboardFileDropList(Forms.Clipboard.GetFileDropList())
            : Array.Empty<string>();
    }

    private static IReadOnlyList<string> NormalizeClipboardFileDropList(StringCollection fileDropList)
    {
        return fileDropList
            .Cast<string>()
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public static async Task<ReadOnlyMemory<byte>> GetImagePngBytesAsync()
    {
        try
        {
            using var image = await ReadClipboardWithRetryAsync(() =>
                Forms.Clipboard.ContainsImage() ? Forms.Clipboard.GetImage() : null);
            if (image is not null)
            {
                return await Task.Run(() =>
                {
                    using var stream = new MemoryStream();
                    image.Save(stream, ImageFormat.Png);
                    return stream.GetBuffer().AsMemory(0, (int)stream.Length);
                });
            }
        }
        catch (Exception ex) when (ex is ExternalException or InvalidOperationException or ArgumentException)
        {
            Debug.WriteLine($"Failed to read Windows Forms image: {ex.Message}");
        }

        var source = await ReadClipboardWithRetryAsync(() =>
            WpfClipboard.ContainsImage() ? WpfClipboard.GetImage() : null);
        if (source is null) return ReadOnlyMemory<byte>.Empty;
        var frozen = source.IsFrozen ? source : source.GetAsFrozen() as BitmapSource;
        if (frozen is null) return ReadOnlyMemory<byte>.Empty;
        return await Task.Run(() =>
        {
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(frozen));
            using var stream = new MemoryStream();
            encoder.Save(stream);
            return stream.GetBuffer().AsMemory(0, (int)stream.Length);
        });
    }

    public static async Task SetFileCopyAsync(string path)
    {
        var fileDropList = new StringCollection
        {
            path
        };

        try
        {
            var dataObject = new Forms.DataObject();
            dataObject.SetFileDropList(fileDropList);
            using var dropEffect = new MemoryStream(BitConverter.GetBytes((int)Forms.DragDropEffects.Copy));
            dataObject.SetData("Preferred DropEffect", dropEffect);

            await WriteClipboardWithRetryAsync(() => Forms.Clipboard.SetDataObject(dataObject, true));
        }
        catch (Exception exception) when (exception is ExternalException
            or InvalidOperationException
            or ArgumentException
            or NotSupportedException)
        {
            await WriteClipboardWithRetryAsync(() => Forms.Clipboard.SetFileDropList(fileDropList));
        }
    }

    private static Task WriteClipboardWithRetryAsync(Action writeClipboard)
    {
        return ReadClipboardWithRetryAsync(() =>
        {
            writeClipboard();
            return true;
        });
    }

    private static async Task<T> ReadClipboardWithRetryAsync<T>(Func<T> readClipboard)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return readClipboard();
            }
            catch (ExternalException) when (attempt < MaxAttempts)
            {
                await Task.Delay(RetryDelayMilliseconds);
            }
            catch (InvalidOperationException) when (attempt < MaxAttempts)
            {
                await Task.Delay(RetryDelayMilliseconds);
            }
        }
    }
}
