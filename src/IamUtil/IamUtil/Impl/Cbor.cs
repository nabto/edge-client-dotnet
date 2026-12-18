namespace Nabto.Edge.ClientIam.Impl;

using PeterO.Cbor;

// Decoding of the IAM CBOR objects. A value of the wrong type throws from PeterO.Cbor, and a missing
// required value throws an IamException; Responses.Decode maps both to CannotParseResponse.
internal static class Cbor
{
    private static string? OptionalString(CBORObject map, string key) => map[key]?.AsString();

    private static string RequiredString(CBORObject map, string key) =>
        OptionalString(map, key) ?? throw new IamException($"The response has no {key}", IamError.CannotParseResponse);

    private static bool? OptionalBoolean(CBORObject map, string key) => map[key]?.AsBoolean();

    public static IReadOnlyList<string> StringArray(CBORObject array)
    {
        if (array.Type != CBORType.Array)
        {
            throw new IamException("The response is not an array", IamError.CannotParseResponse);
        }
        return array.Values.Select(v => v.AsString()).ToList();
    }

    private static PairingMode? ParsePairingMode(string mode) => mode switch
    {
        "LocalOpen" => PairingMode.LocalOpen,
        "PasswordOpen" => PairingMode.PasswordOpen,
        "LocalInitial" => PairingMode.LocalInitial,
        "PasswordInvite" => PairingMode.PasswordInvite,
        _ => null, // modes this library does not know
    };

    public static DeviceDetails DeviceDetails(CBORObject o)
    {
        var modes = new HashSet<PairingMode>();
        if (o["Modes"] is { } modesArray)
        {
            foreach (var mode in StringArray(modesArray))
            {
                if (ParsePairingMode(mode) is { } m)
                {
                    modes.Add(m);
                }
            }
        }
        return new DeviceDetails
        {
            Modes = modes,
            NabtoVersion = OptionalString(o, "NabtoVersion"),
            AppVersion = OptionalString(o, "AppVersion"),
            AppName = OptionalString(o, "AppName"),
            ProductId = OptionalString(o, "ProductId"),
            DeviceId = OptionalString(o, "DeviceId"),
            FriendlyName = OptionalString(o, "FriendlyName"),
        };
    }

    public static IamSettings IamSettings(CBORObject o)
    {
        return new IamSettings
        {
            PasswordOpenPairing = OptionalBoolean(o, "PasswordOpenPairing"),
            PasswordInvitePairing = OptionalBoolean(o, "PasswordInvitePairing"),
            LocalOpenPairing = OptionalBoolean(o, "LocalOpenPairing"),
            PasswordOpenSct = OptionalString(o, "PasswordOpenSct"),
            PasswordOpenPassword = OptionalString(o, "PasswordOpenPassword"),
        };
    }

    public static IamUser IamUser(CBORObject o)
    {
        Fcm? fcm = null;
        if (o["Fcm"] is { } fcmMap)
        {
            var projectId = OptionalString(fcmMap, "ProjectId");
            var token = OptionalString(fcmMap, "Token");
            // The device sets both together; an incomplete configuration is not usable.
            if (projectId != null && token != null)
            {
                fcm = new Fcm(projectId, token);
            }
        }
        return new IamUser
        {
            Username = RequiredString(o, "Username"),
            DisplayName = OptionalString(o, "DisplayName"),
            Fingerprint = OptionalString(o, "Fingerprint"),
            Sct = OptionalString(o, "Sct"),
            Role = OptionalString(o, "Role"),
            Fcm = fcm,
            NotificationCategories = o["NotificationCategories"] is { } categories ? StringArray(categories) : null,
        };
    }
}
