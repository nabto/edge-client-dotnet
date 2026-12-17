namespace Nabto.Edge.ClientIam.Impl;

using PeterO.Cbor;
using Nabto.Edge.Client;

/**
 * <summary>This class contains detailed information about a Nabto Edge Embedded device.</summary>
 */
internal class DeviceInfo
{

    private static Nabto.Edge.ClientIam.DeviceDetails DecodeDeviceDetails(CBORObject cbor)
    {
        var pairingModes = cbor["Modes"];

        var nabtoVersion = cbor["NabtoVersion"];

        var appVersion = cbor["AppVersion"];
        var appName = cbor["AppName"];

        var productId = cbor["ProductId"];
        var deviceId = cbor["DeviceId"];
        var friendlyName = cbor["FriendlyName"];

        var dd = new DeviceDetails();

        if (pairingModes != null)
        {
            var values = pairingModes.Values;
            foreach (var v in values)
            {
                var pairingMode = v.AsString();
                switch (pairingMode)
                {
                    case "LocalOpen": dd.Modes.Add(PairingMode.LOCAL_OPEN); break;
                    case "PasswordOpen": dd.Modes.Add(PairingMode.PASSWORD_OPEN); break;
                    case "LocalInitial": dd.Modes.Add(PairingMode.LOCAL_INITIAL); break;
                    case "PasswordInvite": dd.Modes.Add(PairingMode.PASSWORD_INVITE); break;
                    default: break; // ignore unknown pairing modes.
                }
            }
        }

        if (nabtoVersion != null)
        {
            dd.NabtoVersion = nabtoVersion.AsString();
        }

        if (appVersion != null)
        {
            dd.AppVersion = appVersion.AsString();
        }

        if (appName != null)
        {
            dd.AppName = appName.AsString();
        }

        if (productId != null)
        {
            dd.ProductId = productId.AsString();
        }

        if (deviceId != null)
        {
            dd.DeviceId = deviceId.AsString();
        }

        if (friendlyName != null)
        {
            dd.FriendlyName = friendlyName.AsString();
        }
        return dd;
    }
    internal static async Task<DeviceDetails> GetDeviceDetailsAsync(Nabto.Edge.Client.IConnection connection)
    {
        var response = await connection.CoapAsync(CoapMethod.Get, "/iam/pairing");

        var statusCode = response.StatusCode;
        if (statusCode == 404)
        {
            throw new IamException(IamError.IAM_NOT_SUPPORTED);
        }

        var data = IamExceptionImpl.HandleDefaultCoapCborPayload(response);

        var dd = DecodeDeviceDetails(CBORObject.DecodeFromBytes(response.Payload.ToArray()));

        return dd;
    }

    internal static async Task UpdateDeviceInfoAsync(Nabto.Edge.Client.IConnection connection, string setting, CBORObject value)
    {


        var response = await connection.CoapAsync(CoapMethod.Put, $"/iam/device-info/{setting}", value.EncodeToBytes(), CoapContentFormat.ApplicationCbor);
        IamExceptionImpl.HandleDefaultCoap(response);
    }

    internal static Task UpdateDeviceFriendlyNameAsync(Nabto.Edge.Client.IConnection connection, string friendlyName)
    {
        return UpdateDeviceInfoAsync(connection, "friendly-name", CBORObject.FromObject(friendlyName));
    }

    internal static async Task<List<string>> ListRolesAsync(Nabto.Edge.Client.IConnection connection)
    {
        var response = await connection.CoapAsync(CoapMethod.Get, "/iam/roles");

        var data = IamExceptionImpl.HandleDefaultCoapCborPayload(response);

        CBORObject cborObject = CBORObject.DecodeFromBytes(data);
        List<string> roles = new List<string>();
        foreach (CBORObject i in cborObject.Values)
        {
            roles.Add(i.AsString());
        }

        return roles;

    }

    internal static async Task<List<string>> GetNotificationCategoriesAsync(Nabto.Edge.Client.IConnection connection)
    {
        var response = await connection.CoapAsync(CoapMethod.Get, "/iam/notification-categories");

        var data = IamExceptionImpl.HandleDefaultCoapCborPayload(response);

        CBORObject cborObject = CBORObject.DecodeFromBytes(data);
        List<string> roles = new List<string>();
        foreach (CBORObject i in cborObject.Values)
        {
            roles.Add(i.AsString());
        }

        return roles;

    }
};
