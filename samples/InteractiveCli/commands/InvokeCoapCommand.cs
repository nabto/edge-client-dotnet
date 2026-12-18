using Nabto.Edge.Client;

public class InvokeCoapCommand : AbstractCommand
{
    public InvokeCoapCommand(IConnectionManager connectionManager) : base(connectionManager)
    {
    }

    public override string Help => "Invoke CoAP request on a connection: invoke <id> <method> <path> [<text payload>]";
    public override string Name => "invoke";
    public override int NumArgs => 3;

    public override void Execute(string[] args)
    {
        int id;
        if (!Int32.TryParse(args[0], out id)) {
            Console.WriteLine("Invalid id '{0}'", args[0]);
            return;
        }
        INabtoConnection connection;
        if (!_connectionManager.GetConnection(id, out connection)) {
            Console.WriteLine("No connection with id: {0}", id);
            return;
        }
        if (!Enum.TryParse<CoapMethod>(args[1], ignoreCase: true, out var method)) {
            Console.WriteLine("Invalid method '{0}', use GET, POST, PUT or DELETE", args[1]);
            return;
        }

        try {
            CoapResponse response;
            if (args.Length > 3) {
                var payload = System.Text.Encoding.UTF8.GetBytes(string.Join(' ', args.Skip(3)));
                response = connection.CoapAsync(method, args[2], payload, CoapContentFormat.TextPlain).GetAwaiter().GetResult();
            } else {
                response = connection.CoapAsync(method, args[2]).GetAwaiter().GetResult();
            }
            var payloadString = System.Text.Encoding.UTF8.GetString(response.Payload.Span);
            Console.WriteLine($"Successfully invoked CoAP request, response status is [{response.StatusCode}], format is [{response.ContentFormat}], payload dumped as string:");
            Console.WriteLine(payloadString);
        } catch (Exception e) {
            Console.WriteLine("Failed to invoke CoAP on device: {0}", e.Message);
        }
    }
}
