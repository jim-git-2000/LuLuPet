using System.Collections.Specialized;
using System.Diagnostics;
using System.Drawing;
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
    private const int ClipboardWriteMaxAttempts = 6;
    private const int ClipboardWriteRetryDelayMilliseconds = 25;

    public static void SetText(string text)
    {
        WriteClipboardWithRetry(() => WpfClipboard.SetText(text, WpfTextDataFormat.UnicodeText));
    }

    public static IReadOnlyList<string> GetFileDropList()
    {
        try
        {
            return ReadClipboardWithRetry(ReadWpfClipboardFileDropList);
        }
        catch (Exception exception) when (exception is ExternalException or InvalidOperationException)
        {
            return ReadClipboardWithRetry(ReadFormsClipboardFileDropList);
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
            .Where(File.Exists)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public static byte[]? GetImagePngBytes()
    {
        try
        {
            var imageBytes = ReadClipboardWithRetry(ReadFormsClipboardImagePngBytes);
            if (imageBytes is not null)
            {
                return imageBytes;
            }
        }
        catch (Exception exception) when (exception is ExternalException
            or InvalidOperationException
            or ArgumentException)
        {
            Debug.WriteLine($"Failed to read clipboard image through Windows Forms: {exception.Message}");
        }

        return ReadClipboardWithRetry(ReadWpfClipboardImagePngBytes);
    }

    private static byte[]? ReadFormsClipboardImagePngBytes()
    {
        if (!Forms.Clipboard.ContainsImage())
        {
            return null;
        }

        using var image = Forms.Clipboard.GetImage();
        if (image is null)
        {
            return null;
        }

        using var bitmap = new Bitmap(
            image.Width,
            image.Height,
            global::System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.Clear(System.Drawing.Color.Transparent);
            graphics.DrawImage(image, 0, 0, image.Width, image.Height);
        }

        using var stream = new MemoryStream();
        bitmap.Save(stream, ImageFormat.Png);
        return stream.ToArray();
    }

    private static byte[]? ReadWpfClipboardImagePngBytes()
    {
        if (!WpfClipboard.ContainsImage())
        {
            return null;
        }

        var image = WpfClipboard.GetImage();
        if (image is null)
        {
            return null;
        }

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));

        using var stream = new MemoryStream();
        encoder.Save(stream);
        return stream.ToArray();
    }

    public static void SetFileCopy(string path)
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

            WriteClipboardWithRetry(() => Forms.Clipboard.SetDataObject(dataObject, true));
        }
        catch (Exception exception) when (exception is ExternalException
            or InvalidOperationException
            or ArgumentException
            or NotSupportedException)
        {
            WriteClipboardWithRetry(() => Forms.Clipboard.SetFileDropList(fileDropList));
        }
    }

    private static void WriteClipboardWithRetry(Action writeClipboard)
    {
        ReadClipboardWithRetry(() =>
        {
            writeClipboard();
            return true;
        });
    }

    private static T ReadClipboardWithRetry<T>(Func<T> readClipboard)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return readClipboard();
            }
            catch (ExternalException) when (attempt < ClipboardWriteMaxAttempts)
            {
                System.Threading.Thread.Sleep(ClipboardWriteRetryDelayMilliseconds);
            }
            catch (InvalidOperationException) when (attempt < ClipboardWriteMaxAttempts)
            {
                System.Threading.Thread.Sleep(ClipboardWriteRetryDelayMilliseconds);
            }
        }
    }
}
