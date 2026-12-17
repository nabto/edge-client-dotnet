using Microsoft.Extensions.Logging;
using Xunit;

namespace Nabto.Edge.Client.Tests;

public class NabtoClientTest
{
    [Fact]
    public void SdkVersion()
    {
        var client = NabtoClient.Create();
        var version = client.SdkVersion;
        Assert.True(version.Length > 1);
    }

    [Fact]
    public void CreateDestroyClient()
    {
        for (int i = 0; i < 100; i++)
        {
            var client = NabtoClient.Create();
        }
    }

    private class CapturingLogger : ILogger
    {
        public System.Collections.Concurrent.ConcurrentQueue<(string Message, Dictionary<string, object?> State)> Entries = new();

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            var values = new Dictionary<string, object?>();
            if (state is IEnumerable<KeyValuePair<string, object?>> kvs)
            {
                foreach (var kv in kvs) { values[kv.Key] = kv.Value; }
            }
            Entries.Enqueue((formatter(state, exception), values));
        }
    }

    [Fact]
    public async Task LogMessagesHaveModule()
    {
        var sdkLogger = new CapturingLogger();
        var factory = new TestLoggerFactory(category => category == NabtoClient.SdkLogCategory ? sdkLogger : new CapturingLogger());
        using var client = NabtoClient.Create(new NabtoClientOptions { LoggerFactory = factory });
        using var connection = client.CreateConnection(new ConnectionOptions());
        connection.UpdateOptions(TestDevices.GetCoapDevice().GetConnectOptions());
        connection.UpdateOptions(new ConnectionOptions { PrivateKey = client.CreatePrivateKey() });
        await connection.ConnectAsync();
        await connection.CloseAsync();

        Assert.Equal(new[] { NabtoClient.SdkLogCategory, NabtoClient.LogCategory }, factory.Categories.OrderByDescending(c => c.Length));
        Assert.NotEmpty(sdkLogger.Entries);
        Assert.Contains(sdkLogger.Entries, e => e.State.TryGetValue("Module", out var m) && !string.IsNullOrEmpty(m as string));
        Assert.All(sdkLogger.Entries, e => Assert.Equal($"[{e.State["Module"]}] {e.State["Message"]}", e.Message));
    }

    [Fact]
    public async Task SetLoggerReceivesSdkMessages()
    {
        var logger = new CapturingLogger();
        using var client = NabtoClient.Create();
#pragma warning disable CS0618 // SetLogger is obsolete, and kept for one release.
        client.SetLogger(logger);
#pragma warning restore CS0618
        using var connection = client.CreateConnection(new ConnectionOptions());
        connection.UpdateOptions(TestDevices.GetCoapDevice().GetConnectOptions());
        connection.UpdateOptions(new ConnectionOptions { PrivateKey = client.CreatePrivateKey() });
        await connection.ConnectAsync();
        await connection.CloseAsync();

        Assert.Contains(logger.Entries, e => e.State.TryGetValue("Module", out var m) && !string.IsNullOrEmpty(m as string));
    }
}
