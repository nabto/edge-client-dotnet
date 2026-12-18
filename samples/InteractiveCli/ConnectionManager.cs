using Nabto.Edge.Client;
using Microsoft.Extensions.Logging;

public class ConnectionEntry
{
    public string DeviceId { get; }
    public string ProductId { get; }
    public INabtoConnection Connection { get; }

    public ConnectionEntry(string deviceId, string productId, INabtoConnection connection)
    {
        DeviceId = deviceId;
        ProductId = productId;
        Connection = connection;
    }
}

public interface IConnectionManager
{
    int AddConnection(ConnectionEntry connection);
    Task CloseAsync();
    int Connect(string deviceId, string productId, string? sct = null);
    bool GetConnection(int id, out INabtoConnection connection);
    Dictionary<int, ConnectionEntry> GetConnectionEntries();
    bool RemoveConnection(int id);
    Task StopAsync();
}

public sealed class ConnectionManager : IAsyncDisposable, IConnectionManager
{
    private const string _privateKeyFileName = "private-key.pem";
    private readonly Dictionary<int, ConnectionEntry> _connections = new Dictionary<int, ConnectionEntry>();
    private int _idCounter = 0;
    private readonly ILoggerFactory _loggerFactory;
    private readonly INabtoClient _client;
    private readonly string _privateKey;

    public ConnectionManager()
    {
        _loggerFactory = LoggerFactory.Create(builder => builder.AddConsole());
        _client = NabtoClient.Create(new NabtoClientOptions { LoggerFactory = _loggerFactory });

        if (File.Exists(_privateKeyFileName))
        {
            _privateKey = File.ReadAllText(_privateKeyFileName);
        }
        else
        {
            _privateKey = _client.CreatePrivateKey();
            File.WriteAllText(_privateKeyFileName, _privateKey);
        }
    }

    public async Task CloseAsync()
    {
        var tasks = new List<Task>();
        foreach (var entry in _connections.Values)
        {
            tasks.Add(entry.Connection.CloseAsync());
        }
        await Task.WhenAll(tasks);
    }

    // Closes and disposes all connections.
    public async Task StopAsync()
    {
        List<ConnectionEntry> entries;
        lock (_connections)
        {
            entries = _connections.Values.ToList();
            _connections.Clear();
        }
        foreach (var entry in entries)
        {
            await entry.Connection.DisposeAsync();
        }
    }

    public int Connect(string deviceId, string productId, string? sct = null)
    {
        var connection = _client.CreateConnection(new ConnectionOptions
        {
            PrivateKey = _privateKey,
            DeviceId = deviceId,
            ProductId = productId,
            ServerConnectToken = sct,
        });
        try
        {
            connection.ConnectAsync().GetAwaiter().GetResult();
            Console.WriteLine("Successfully connected to device {0} {1}", productId, deviceId);
        }
        catch (Exception e)
        {
            Console.WriteLine("Failed to connect to device: {0}", e.Message);
            connection.Dispose();
            return -1;
        }
        return AddConnection(new ConnectionEntry(deviceId, productId, connection));
    }

    public int AddConnection(ConnectionEntry connection)
    {
        lock (_connections)
        {
            var id = _idCounter++;
            Console.WriteLine("Adding connection [{0}]", id);
            connection.Connection.StateChanged += (_, e) =>
            {
                Console.WriteLine("Got connection event {0} on connection [{1}]", e.Event, id);
            };
            _connections[id] = connection;
            return id;
        }
    }

    public bool RemoveConnection(int id)
    {
        lock (_connections)
        {
            return _connections.Remove(id);
        }
    }

    public bool GetConnection(int id, out INabtoConnection connection)
    {
        lock (_connections)
        {
            if (_connections.TryGetValue(id, out var entry))
            {
                connection = entry.Connection;
                return true;
            }
            connection = null!;
            return false;
        }
    }

    public Dictionary<int, ConnectionEntry> GetConnectionEntries()
    {
        return _connections;
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync();
        _client.Dispose();
        _loggerFactory.Dispose();
    }
}
