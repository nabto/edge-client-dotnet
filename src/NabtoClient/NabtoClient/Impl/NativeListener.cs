using System.Runtime.InteropServices;

namespace Nabto.Edge.Client.Impl;
using Nabto.Edge.Client.Impl.Interop;

/// <summary>
/// A native SDK listener (mDNS results, connection events) read as an async sequence. It owns the
/// listener, its future and the native slot which the SDK writes each value to.
///
/// The next value is only requested when the consumer asks for it, so whenever the sequence ends
/// (normally, by an exception, or because the consumer stops) no request is outstanding, and the
/// slot can be freed without the SDK writing to it afterwards.
/// </summary>
internal sealed class NativeListener<T>
{
    /// <summary>Asks the SDK for the next value, which it writes to the slot when the future resolves.</summary>
    internal delegate void Request(ListenerHandle listener, FutureHandle future, IntPtr slot);

    /// <summary>Reads a value from the slot after the future resolved with OK.</summary>
    internal delegate T Read(IntPtr slot);

    private readonly ListenerImpl _listener;
    private readonly FutureImpl _future;
    private readonly Request _request;
    private readonly Read _read;
    private readonly int _slotSize;

    internal NativeListener(NabtoClientImpl client, int slotSize, Request request, Read read)
    {
        _listener = ListenerImpl.Create(client);
        try
        {
            _future = FutureImpl.Create(client);
        }
        catch
        {
            _listener.Dispose();
            throw;
        }
        _slotSize = slotSize;
        _request = request;
        _read = read;
    }

    internal ListenerHandle Handle => _listener.Handle;

    /// <summary>Stops the listener: an outstanding or later request ends the sequence.</summary>
    internal void Stop()
    {
        _listener.Stop();
    }

    /// <summary>Frees the listener without reading it, for a listener which was never read.</summary>
    internal void Dispose()
    {
        _future.Dispose();
        _listener.Dispose();
    }

    /// <summary>
    /// The values, until the listener is stopped. Throws <see cref="NabtoException"/> on any other
    /// error, instead of asking again. Frees the listener when the sequence ends. Read it once.
    /// </summary>
    internal async IAsyncEnumerable<T> ReadAllAsync()
    {
        IntPtr slot = Marshal.AllocHGlobal(_slotSize);
        LiveNativeObjects.MemoryAllocated();
        try
        {
            while (true)
            {
                _request(_listener.Handle, _future.Handle, slot);
                int ec = await _future.WaitAsync().ConfigureAwait(false);
                if (ec == NabtoClientError.STOPPED)
                {
                    yield break;
                }
                if (ec != NabtoClientError.OK)
                {
                    throw NabtoExceptionFactory.Create(ec);
                }
                yield return _read(slot);
            }
        }
        finally
        {
            Marshal.FreeHGlobal(slot);
            LiveNativeObjects.MemoryFreed();
            Dispose();
        }
    }
}
