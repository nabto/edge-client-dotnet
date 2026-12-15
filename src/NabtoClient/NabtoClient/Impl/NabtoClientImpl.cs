using Microsoft.Extensions.Logging;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Nabto.Edge.Client.Impl;
using Nabto.Edge.Client.Impl.Interop;

/// <inheritdoc/>
public class NabtoClientImpl : Nabto.Edge.Client.INabtoClient
{
    private IntPtr _handle;
    // Weak, so the log callback does not keep the client alive. Freed when the client is freed,
    // after which the SDK makes no more callbacks.
    private GCHandle? _logHandle;

    internal ILogger? Logger { get; private set; }

    internal bool _disposed;

    internal static NabtoClientImpl Create()
    {
        IntPtr ptr = NativeMethods.nabto_client_new();
        if (ptr == IntPtr.Zero)
        {
            throw new AllocationException("Could not allocate NabtoClient");
        }
        LiveNativeObjects.HandleCreated();
        return new NabtoClientImpl(ptr);
    }

    internal NabtoClientImpl(IntPtr h)
    {
        _handle = h;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <inheritdoc/>
    public ValueTask DisposeAsync()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
        return ValueTask.CompletedTask;
    }

    /// <inheritdoc/>
    ~NabtoClientImpl()
    {
        Dispose(false);
    }

    /// <summary>Do the actual resource disposal here</summary>
    protected void Dispose(bool disposing)
    {
        if (!_disposed)
        {
            int ec = NativeMethods.nabto_client_free2(_handle);
            if (ec != NabtoClientError.OK)
            {
                // COULD_BLOCK: called from an SDK callback thread, nothing is freed.
                if (disposing)
                {
                    throw NabtoExceptionFactory.Create(ec);
                }
                return;
            }
            LiveNativeObjects.HandleFreed();
            _logHandle?.Free();
            _logHandle = null;
            _disposed = true;
        }
    }

    /// <inheritdoc/>
    public void Stop()
    {
        int ec = NativeMethods.nabto_client_stop2(GetHandle());
        if (ec != NabtoClientError.OK)
        {
            throw NabtoExceptionFactory.Create(ec);
        }
    }


    /// <inheritdoc/>
    public IntPtr GetHandle()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException("NabtoClient", "The NabtoClient instance has been disposed.");
        }
        return _handle;
    }

    /// <inheritdoc/>
    public unsafe string GetVersion()
    {
        return Utf8.FromSdk(NativeMethods.nabto_client_version());
    }

    /// <inheritdoc/>
    public unsafe string CreatePrivateKey()
    {
        int ec = NativeMethods.nabto_client_create_private_key(GetHandle(), out byte* privateKey);
        if (ec != 0)
        {
            throw NabtoExceptionFactory.Create(ec);
        }
        return Utf8.FromSdkAndFree(privateKey);
    }

    /// <inheritdoc/>
    public Nabto.Edge.Client.IConnection CreateConnection()
    {
        return Nabto.Edge.Client.Impl.ConnectionImpl.Create(this);
    }

    /// <inheritdoc/>
    public Nabto.Edge.Client.IMdnsScanner CreateMdnsScanner(string subtype = "")
    {
        return Nabto.Edge.Client.Impl.MdnsScannerImpl.Create(this, subtype);
    }

    /*
    typedef enum NabtoClientLogSeverity_ {
    NABTO_CLIENT_LOG_SEVERITY_ERROR,
    NABTO_CLIENT_LOG_SEVERITY_WARN,
    NABTO_CLIENT_LOG_SEVERITY_INFO,
    NABTO_CLIENT_LOG_SEVERITY_DEBUG,
    NABTO_CLIENT_LOG_SEVERITY_TRACE,
} NabtoClientLogSeverity;
*/

    private static LogLevel NabtoLogLevelToLogLevel(int level)
    {
        switch (level)
        {
            case 0: return LogLevel.Error;
            case 1: return LogLevel.Warning;
            case 2: return LogLevel.Information;
            case 3: return LogLevel.Debug;
            case 4: return LogLevel.Trace;
            default: return LogLevel.Error;
        }
    }

    // The most verbose SDK level the logger has enabled, so the SDK does not produce messages which
    // the logger drops.
    private static string SdkLogLevel(ILogger logger)
    {
        if (logger.IsEnabled(LogLevel.Trace)) return "trace";
        if (logger.IsEnabled(LogLevel.Debug)) return "debug";
        if (logger.IsEnabled(LogLevel.Information)) return "info";
        if (logger.IsEnabled(LogLevel.Warning)) return "warn";
        return "error";
    }

    // Called by the SDK on its threads. An exception must not escape into native code, where it ends
    // the process, so a failing logger loses the message instead.
    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static unsafe void LogCallback(IntPtr logMessage, IntPtr userData)
    {
        try
        {
            if (GCHandle.FromIntPtr(userData).Target is not NabtoClientImpl client || client.Logger is not { } logger)
            {
                return;
            }
            LogLevel level = NabtoLogLevelToLogLevel(NativeMethods.nabto_client_log_message_get_severity(logMessage));
            if (!logger.IsEnabled(level))
            {
                return;
            }
            string module = Utf8.FromSdk(NativeMethods.nabto_client_log_message_get_module(logMessage));
            string message = Utf8.FromSdk(NativeMethods.nabto_client_log_message_get_message(logMessage));
            // Pass the message as an argument, not as the template, so braces in it are not parsed as placeholders.
            Microsoft.Extensions.Logging.LoggerExtensions.Log(logger, level, "[{Module}] {Message}", module, message);
        }
        catch
        {
        }
    }

    /// <inheritdoc/>
    public unsafe void SetLogger(ILogger logger)
    {
        int ec = NativeMethods.nabto_client_set_log_level(GetHandle(), SdkLogLevel(logger));
        if (ec != NabtoClientError.OK)
        {
            throw NabtoExceptionFactory.Create(ec);
        }
        Logger = logger;
        if (_logHandle == null)
        {
            var handle = GCHandle.Alloc(this, GCHandleType.Weak);
            ec = NativeMethods.nabto_client_set_log_callback(GetHandle(), &LogCallback, GCHandle.ToIntPtr(handle));
            if (ec != NabtoClientError.OK)
            {
                handle.Free();
                throw NabtoExceptionFactory.Create(ec);
            }
            _logHandle = handle;
        }
    }
}
