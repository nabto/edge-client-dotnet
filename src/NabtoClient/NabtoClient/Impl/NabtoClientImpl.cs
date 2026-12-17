using Microsoft.Extensions.Logging;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Nabto.Edge.Client.Impl;
using Nabto.Edge.Client.Impl.Interop;

internal sealed class NabtoClientImpl : Nabto.Edge.Client.INabtoClient
{
    private readonly ClientHandle _handle;

    /// <summary>The wrapper's own logger.</summary>
    internal ILogger? Logger { get; private set; }

    /// <summary>The logger of the SDK's messages.</summary>
    private ILogger? SdkLogger { get; set; }

    internal bool _disposed;

    internal static NabtoClientImpl Create(NabtoClientOptions options)
    {
        var client = new NabtoClientImpl(NabtoHandle.Wrap<ClientHandle>(NativeMethods.nabto_client_new(), "NabtoClient"));
        if (options.LoggerFactory is { } factory)
        {
            try
            {
                client.SetLoggers(factory.CreateLogger(NabtoClient.SdkLogCategory), factory.CreateLogger(NabtoClient.LogCategory));
            }
            catch
            {
                client.Dispose();
                throw;
            }
        }
        return client;
    }

    private NabtoClientImpl(ClientHandle handle)
    {
        _handle = handle;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _disposed = true;
        // Frees the native client (which stops it) once no call uses it. Never throws: on an SDK
        // callback thread the free is moved to the thread pool.
        _handle.Dispose();
    }

    /// <inheritdoc/>
    public ValueTask DisposeAsync()
    {
        Dispose();
        return ValueTask.CompletedTask;
    }

    /// <inheritdoc/>
    public void Stop()
    {
        int ec = NativeMethods.nabto_client_stop2(Handle);
        if (ec != ErrorCodes.Ok)
        {
            throw NabtoExceptionFactory.Create(ec);
        }
    }

    internal ClientHandle Handle
    {
        get
        {
            if (_disposed)
            {
                throw new ObjectDisposedException("NabtoClient", "The NabtoClient instance has been disposed.");
            }
            return _handle;
        }
    }

    /// <inheritdoc/>
    public unsafe string SdkVersion => Utf8.FromSdk(NativeMethods.nabto_client_version());

    /// <inheritdoc/>
    public unsafe string CreatePrivateKey()
    {
        int ec = NativeMethods.nabto_client_create_private_key(Handle, out byte* privateKey);
        if (ec != 0)
        {
            throw NabtoExceptionFactory.Create(ec);
        }
        return Utf8.FromSdkAndFree(privateKey);
    }

    /// <inheritdoc/>
    public INabtoConnection CreateConnection(ConnectionOptions options)
    {
        return ConnectionImpl.Create(this, options);
    }

    /// <inheritdoc/>
    public IAsyncEnumerable<MdnsResult> ScanMdnsAsync(string subtype = "", CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(subtype);
        return MdnsScan.ScanAsync(this, subtype, cancellationToken);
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
            if (GCHandle.FromIntPtr(userData).Target is not NabtoClientImpl client || client.SdkLogger is not { } logger)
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
    [Obsolete("Use NabtoClientOptions.LoggerFactory with NabtoClient.Create. SetLogger will be removed in a later version.")]
    public void SetLogger(ILogger logger)
    {
        SetLoggers(logger, logger);
    }

    private unsafe void SetLoggers(ILogger sdkLogger, ILogger logger)
    {
        int ec = NativeMethods.nabto_client_set_log_level(Handle, SdkLogLevel(sdkLogger));
        if (ec != ErrorCodes.Ok)
        {
            throw NabtoExceptionFactory.Create(ec);
        }
        SdkLogger = sdkLogger;
        Logger = logger;
        if (_handle.LogCallbackData == null)
        {
            // Weak, so the log callback does not keep the client alive.
            var data = GCHandle.Alloc(this, GCHandleType.Weak);
            ec = NativeMethods.nabto_client_set_log_callback(Handle, &LogCallback, GCHandle.ToIntPtr(data));
            if (ec != ErrorCodes.Ok)
            {
                data.Free();
                throw NabtoExceptionFactory.Create(ec);
            }
            _handle.LogCallbackData = data;
        }
    }
}
