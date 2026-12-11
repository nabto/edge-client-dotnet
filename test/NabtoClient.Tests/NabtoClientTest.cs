using Microsoft.Extensions.Logging;
using Xunit;

namespace Nabto.Edge.Client.Tests;

public class NabtoClientTest
{
    [Fact]
    public void GetVersion()
    {
        var client = INabtoClient.Create();
        var version = client.GetVersion();
        Assert.True(version.Length > 1);
    }

    [Fact]
    public void CreateDestroyClient()
    {
        for (int i = 0; i < 100; i++)
        {
            var client = INabtoClient.Create();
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
        var logger = new CapturingLogger();
        var client = INabtoClient.Create();
        client.SetLogger(logger);
        var connection = client.CreateConnection();
        connection.SetOptions(TestDevices.GetCoapDevice().GetConnectOptions());
        connection.SetOptions(new ConnectionOptions { PrivateKey = client.CreatePrivateKey() });
        await connection.ConnectAsync();
        await connection.CloseAsync();

        Assert.NotEmpty(logger.Entries);
        Assert.Contains(logger.Entries, e => e.State.TryGetValue("Module", out var m) && !string.IsNullOrEmpty(m as string));
        Assert.All(logger.Entries, e => Assert.Equal($"[{e.State["Module"]}] {e.State["Message"]}", e.Message));
    }
}
