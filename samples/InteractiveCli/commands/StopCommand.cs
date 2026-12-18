using Nabto.Edge.Client;

public class StopCommand : AbstractCommand
{
    public StopCommand(IConnectionManager connectionManager) : base(connectionManager)
    {
    }

    public override string Help => "Close all connections.";

    public override string Name => "stop";

    public override int NumArgs => 0;
    
    public override void Execute(string[] args)
    {
        // Closes and disposes all connections.
        _connectionManager.StopAsync().GetAwaiter().GetResult();
    }
}