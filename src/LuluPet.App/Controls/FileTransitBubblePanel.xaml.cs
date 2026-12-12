using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using LuluPet.App.Services;
using LuluPet.Core.FileTransit;
using WpfDataFormats = System.Windows.DataFormats;
using WpfDragDropEffects = System.Windows.DragDropEffects;
using WpfDragEventArgs = System.Windows.DragEventArgs;
using WpfKey = System.Windows.Input.Key;
using WpfKeyboard = System.Windows.Input.Keyboard;
using WpfKeyEventArgs = System.Windows.Input.KeyEventArgs;
using WpfModifierKeys = System.Windows.Input.ModifierKeys;
using WpfMouseButtonEventArgs = System.Windows.Input.MouseButtonEventArgs;

namespace LuluPet.App.Controls;

public partial class FileTransitBubblePanel : System.Windows.Controls.UserControl
{
    public FileTransitBubblePanel()
    {
        InitializeComponent();
        ApplySnapshot(new FileTransitSnapshot(string.Empty, Array.Empty<FileTransitItem>()));
    }

    public event EventHandler? CloseRequested;

    public event EventHandler? OpenFolderRequested;

    public event EventHandler<IReadOnlyList<string>>? FilesDropped;

    public event EventHandler? PasteRequested;

    public event EventHandler<string>? FileOpenRequested;

    public event EventHandler<string>? FileCopyRequested;

    public void ApplySnapshot(FileTransitSnapshot snapshot)
    {
        var viewItems = snapshot.Items
            .Select(item => new FileTransitViewItem(item))
            .ToArray();

        FileListBox.ItemsSource = viewItems;
        EmptyText.Visibility = viewItems.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        StatusText.Text = viewItems.Length == 0 ? "拖入文件可暂存" : $"共 {viewItems.Length} 个文件";
        FolderText.Text = snapshot.FolderPath;
    }

    public void SetStatus(string message)
    {
        StatusText.Text = message;
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    private void OpenFolderButton_Click(object sender, RoutedEventArgs e)
    {
        OpenFolderRequested?.Invoke(this, EventArgs.Empty);
    }

    private void FileTransitPanel_PreviewKeyDown(object sender, WpfKeyEventArgs e)
    {
        if (e.Key == WpfKey.V
            && (WpfKeyboard.Modifiers & WpfModifierKeys.Control) == WpfModifierKeys.Control)
        {
            PasteRequested?.Invoke(this, EventArgs.Empty);
            e.Handled = true;
        }
    }

    private void FileListBox_MouseDoubleClick(object sender, WpfMouseButtonEventArgs e)
    {
        if (TryGetFileItem(e.OriginalSource, out var item))
        {
            FileOpenRequested?.Invoke(this, item.FullPath);
            e.Handled = true;
        }
    }

    private void FileListBox_PreviewMouseRightButtonUp(object sender, WpfMouseButtonEventArgs e)
    {
        if (TryGetFileItem(e.OriginalSource, out var item))
        {
            FileCopyRequested?.Invoke(this, item.FullPath);
            e.Handled = true;
        }
    }

    private void FileTransitPanel_DragEnter(object sender, WpfDragEventArgs e)
    {
        ApplyDragEffects(e);
    }

    private void FileTransitPanel_DragOver(object sender, WpfDragEventArgs e)
    {
        ApplyDragEffects(e);
    }

    private void FileTransitPanel_Drop(object sender, WpfDragEventArgs e)
    {
        if (!TryGetDroppedFiles(e, out var files))
        {
            e.Effects = WpfDragDropEffects.None;
            e.Handled = true;
            return;
        }

        e.Effects = WpfDragDropEffects.Copy;
        FilesDropped?.Invoke(this, files);
        e.Handled = true;
    }

    private static void ApplyDragEffects(WpfDragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(WpfDataFormats.FileDrop)
            ? WpfDragDropEffects.Copy
            : WpfDragDropEffects.None;
        e.Handled = true;
    }

    private static bool TryGetDroppedFiles(WpfDragEventArgs e, out IReadOnlyList<string> files)
    {
        files = Array.Empty<string>();
        if (!e.Data.GetDataPresent(WpfDataFormats.FileDrop))
        {
            return false;
        }

        if (e.Data.GetData(WpfDataFormats.FileDrop) is not string[] paths)
        {
            return false;
        }

        files = paths;
        return paths.Length > 0;
    }

    private static bool TryGetFileItem(object originalSource, out FileTransitViewItem item)
    {
        item = default!;
        for (var current = originalSource as DependencyObject; current is not null;
             current = VisualTreeHelper.GetParent(current))
        {
            if (current is ListBoxItem { DataContext: FileTransitViewItem viewItem })
            {
                item = viewItem;
                return true;
            }
        }

        return false;
    }

    private static string FormatModifiedAt(DateTimeOffset modifiedAt)
    {
        var localTime = modifiedAt.LocalDateTime;
        return localTime.Date == DateTime.Today
            ? localTime.ToString("HH:mm")
            : localTime.ToString("MM-dd HH:mm");
    }

    private sealed record FileTransitViewItem(FileTransitItem Item)
    {
        public string Name => Item.Name;
        public string FullPath => Item.FullPath;
        public string SizeText => FileTransitService.FormatSize(Item.SizeBytes);
        public string ModifiedAtText => FormatModifiedAt(Item.ModifiedAt);
    }
}
