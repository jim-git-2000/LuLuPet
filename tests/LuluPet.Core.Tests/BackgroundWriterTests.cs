using LuluPet.Core.Config;
using LuluPet.Core.Storage;
using Xunit;

namespace LuluPet.Core.Tests;

public sealed class BackgroundWriterTests
{
    [Fact]
    public void ShutdownDrainsEventsInOrderAndRecoversFromFailedWrites()
    {
        var saved = new List<int>();
        var writer = new BackgroundWriter<int>(item =>
        {
            if (item == 2) throw new IOException("Transient failure");
            saved.Add(item);
        });
        for (var i = 0; i < 100; i++) writer.Enqueue(i);
        writer.Dispose();
        Assert.Equal(Enumerable.Range(0, 100).Where(i => i != 2), saved);
        Assert.True(writer.LastError is null);
        Assert.Throws<ObjectDisposedException>(() => writer.Enqueue(100));
    }

    [Fact]
    public void LastFailureIsAvailableAfterShutdown()
    {
        var writer = new BackgroundWriter<int>(_ => throw new IOException());
        writer.Enqueue(1);
        writer.Dispose();
        Assert.True(writer.LastError is IOException);
    }

    [Fact]
    public async Task SnapshotUpdatesReplacePendingWorkWithoutInterruptingTheActiveWrite()
    {
        var saved = new List<int>();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var release = new ManualResetEventSlim();
        var writer = new BackgroundWriter<int>(item =>
        {
            entered.TrySetResult();
            if (!release.Wait(TimeSpan.FromSeconds(10))) throw new TimeoutException();
            saved.Add(item);
        }, latestOnly: true);

        try
        {
            writer.Enqueue(1);
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
            for (var i = 2; i <= 100; i++) writer.Enqueue(i);
        }
        finally
        {
            release.Set();
            writer.Dispose();
        }

        Assert.Equal(new[] { 1, 100 }, saved);
    }

    [Fact]
    public void PreparedSettingsAreIsolatedFromSubsequentSliderChanges()
    {
        var directory = Directory.CreateTempSubdirectory("lulupet-settings-");
        try
        {
            var store = new JsonSettingsStore(Path.Combine(directory.FullName, "settings.json"));
            var settings = new AppSettings();
            settings.Appearance.Scale = 0.75;
            var save = store.PrepareSave(settings);
            settings.Appearance.Scale = 1.4;
            save();
            Assert.Equal(0.75, store.Load().Appearance.Scale);
            Assert.Single(directory.GetFiles());
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
