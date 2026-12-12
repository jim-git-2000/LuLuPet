using LuluPet.Core.FileTransit;
using Xunit;

namespace LuluPet.Core.Tests;

public sealed class FileTransitWriterTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("lulupet-copy-").FullName;

    [Fact]
    public void FailedCopyLeavesNoPartialFile()
    {
        Assert.Throws<IOException>(() => FileTransitWriter.Write(_folder, "image.png", stream =>
        {
            stream.WriteByte(1);
            throw new IOException("Copy interrupted");
        }));
        Assert.Empty(Directory.EnumerateFileSystemEntries(_folder));
    }

    [Fact]
    public void CopyPreservesContentAndTimestampWhenSourceIsAlreadyInTheFolder()
    {
        var source = Path.Combine(_folder, "draft.txt");
        File.WriteAllText(source, "原稿");
        File.SetLastWriteTimeUtc(source, new DateTime(2026, 1, 5, 6, 7, 8, DateTimeKind.Utc));

        var copy = FileTransitWriter.Copy(_folder, source);

        Assert.Equal(Path.Combine(_folder, "draft (1).txt"), copy);
        Assert.Equal("原稿", File.ReadAllText(copy));
        Assert.Equal(File.GetLastWriteTimeUtc(source), File.GetLastWriteTimeUtc(copy));
        Assert.Equal(2, Directory.GetFiles(_folder).Length);
    }

    [Fact]
    public async Task ConcurrentCopiesDoNotOverwriteAFileOrFolder()
    {
        Directory.CreateDirectory(Path.Combine(_folder, "same.txt"));
        var paths = await Task.WhenAll(Enumerable.Range(0, 8).Select(index =>
            Task.Run(() => FileTransitWriter.Write(_folder, "same.txt", stream => stream.WriteByte((byte)index)))));
        Assert.Equal(8, paths.Distinct().Count());
        Assert.Equal(8, Directory.GetFiles(_folder).Length);
        for (var i = 0; i < paths.Length; i++)
        {
            Assert.Equal(new byte[] { (byte)i }, File.ReadAllBytes(paths[i]));
        }
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);
}
