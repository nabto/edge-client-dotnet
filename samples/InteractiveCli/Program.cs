public class InteractiveCli
{
    public static async Task<int> Main()
    {
        await using (var connectionManager = new ConnectionManager())
        {
            CommandInvoker invoker = new CommandInvoker(connectionManager);
            invoker.Run();
        }
        Console.WriteLine("Exiting.");
        return 0;
    }
}
