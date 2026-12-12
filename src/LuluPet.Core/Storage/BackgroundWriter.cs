using System.Diagnostics;
using System.Threading.Channels;

namespace LuluPet.Core.Storage;

/// <summary>Runs disk writes off the UI thread and drains them before shutdown.</summary>
public sealed class BackgroundWriter<T> : IDisposable
{
    private readonly Channel<T> _channel;
    private readonly Task _worker;
    private volatile Exception? _lastError;

    // A replaceable snapshot may supersede a pending one. Events must be kept in order.
    public BackgroundWriter(Action<T> write, bool latestOnly = false)
    {
        ArgumentNullException.ThrowIfNull(write);
        _channel = latestOnly
            ? Channel.CreateBounded<T>(new BoundedChannelOptions(1)
            {
                SingleReader = true,
                FullMode = BoundedChannelFullMode.DropOldest
            })
            : Channel.CreateUnbounded<T>(new UnboundedChannelOptions { SingleReader = true });
        _worker = DrainAsync(write);
    }

    public Exception? LastError => _lastError;

    public void Enqueue(T item)
    {
        if (!_channel.Writer.TryWrite(item)) throw new ObjectDisposedException(nameof(BackgroundWriter<T>));
    }

    public void Dispose()
    {
        _channel.Writer.TryComplete();
        _worker.GetAwaiter().GetResult();
    }

    private async Task DrainAsync(Action<T> write)
    {
        await foreach (var item in _channel.Reader.ReadAllAsync().ConfigureAwait(false))
        {
            try
            {
                write(item);
                _lastError = null;
            }
            catch (Exception error)
            {
                _lastError = error;
                Debug.WriteLine($"Background write failed: {error.Message}");
            }
        }
    }
}
