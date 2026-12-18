namespace Nabto.Edge.ClientIam.Impl;

using System.Formats.Cbor;

// Encoding and decoding of the IAM CBOR objects with System.Formats.Cbor. A value of the wrong type or
// malformed CBOR throws from CborReader, and a missing required value throws an IamException;
// Responses.Decode maps both to CannotParseResponse.
internal static class Cbor
{
    public static byte[] Text(string value)
    {
        var writer = new CborWriter();
        writer.WriteTextString(value);
        return writer.Encode();
    }

    public static byte[] Boolean(bool value)
    {
        var writer = new CborWriter();
        writer.WriteBoolean(value);
        return writer.Encode();
    }

    public static byte[] TextArray(IEnumerable<string> values)
    {
        var list = values.ToList();
        var writer = new CborWriter();
        writer.WriteStartArray(list.Count);
        foreach (var value in list)
        {
            writer.WriteTextString(value);
        }
        writer.WriteEndArray();
        return writer.Encode();
    }

    public static byte[] TextMap(params (string Key, string Value)[] entries)
    {
        var writer = new CborWriter();
        writer.WriteStartMap(entries.Length);
        foreach (var (key, value) in entries)
        {
            writer.WriteTextString(key);
            writer.WriteTextString(value);
        }
        writer.WriteEndMap();
        return writer.Encode();
    }

    private static string? ReadOptionalString(CborReader reader)
    {
        if (reader.PeekState() == CborReaderState.Null)
        {
            reader.ReadNull();
            return null;
        }
        return reader.ReadTextString();
    }

    private static bool? ReadOptionalBoolean(CborReader reader)
    {
        if (reader.PeekState() == CborReaderState.Null)
        {
            reader.ReadNull();
            return null;
        }
        return reader.ReadBoolean();
    }

    // Reads a map with text keys. readValue reads the value of a key and returns false for a key it
    // doesn't know, whose value is then skipped.
    private static void ReadMap(CborReader reader, Func<string, bool> readValue)
    {
        reader.ReadStartMap();
        while (reader.PeekState() != CborReaderState.EndMap)
        {
            if (!readValue(reader.ReadTextString()))
            {
                reader.SkipValue();
            }
        }
        reader.ReadEndMap();
    }

    public static IReadOnlyList<string> StringArray(CborReader reader)
    {
        var values = new List<string>();
        reader.ReadStartArray();
        while (reader.PeekState() != CborReaderState.EndArray)
        {
            values.Add(reader.ReadTextString());
        }
        reader.ReadEndArray();
        return values;
    }

    private static PairingMode? ParsePairingMode(string mode) => mode switch
    {
        "LocalOpen" => PairingMode.LocalOpen,
        "PasswordOpen" => PairingMode.PasswordOpen,
        "LocalInitial" => PairingMode.LocalInitial,
        "PasswordInvite" => PairingMode.PasswordInvite,
        _ => null, // modes this library does not know
    };

    public static DeviceDetails DeviceDetails(CborReader reader)
    {
        var modes = new HashSet<PairingMode>();
        string? nabtoVersion = null, appVersion = null, appName = null, productId = null, deviceId = null, friendlyName = null;
        ReadMap(reader, key =>
        {
            switch (key)
            {
                case "Modes":
                    foreach (var mode in StringArray(reader))
                    {
                        if (ParsePairingMode(mode) is { } m)
                        {
                            modes.Add(m);
                        }
                    }
                    return true;
                case "NabtoVersion": nabtoVersion = ReadOptionalString(reader); return true;
                case "AppVersion": appVersion = ReadOptionalString(reader); return true;
                case "AppName": appName = ReadOptionalString(reader); return true;
                case "ProductId": productId = ReadOptionalString(reader); return true;
                case "DeviceId": deviceId = ReadOptionalString(reader); return true;
                case "FriendlyName": friendlyName = ReadOptionalString(reader); return true;
                default: return false;
            }
        });
        return new DeviceDetails
        {
            Modes = modes,
            NabtoVersion = nabtoVersion,
            AppVersion = appVersion,
            AppName = appName,
            ProductId = productId,
            DeviceId = deviceId,
            FriendlyName = friendlyName,
        };
    }

    public static IamSettings IamSettings(CborReader reader)
    {
        bool? passwordOpenPairing = null, passwordInvitePairing = null, localOpenPairing = null;
        string? passwordOpenSct = null, passwordOpenPassword = null;
        ReadMap(reader, key =>
        {
            switch (key)
            {
                case "PasswordOpenPairing": passwordOpenPairing = ReadOptionalBoolean(reader); return true;
                case "PasswordInvitePairing": passwordInvitePairing = ReadOptionalBoolean(reader); return true;
                case "LocalOpenPairing": localOpenPairing = ReadOptionalBoolean(reader); return true;
                case "PasswordOpenSct": passwordOpenSct = ReadOptionalString(reader); return true;
                case "PasswordOpenPassword": passwordOpenPassword = ReadOptionalString(reader); return true;
                default: return false;
            }
        });
        return new IamSettings
        {
            PasswordOpenPairing = passwordOpenPairing,
            PasswordInvitePairing = passwordInvitePairing,
            LocalOpenPairing = localOpenPairing,
            PasswordOpenSct = passwordOpenSct,
            PasswordOpenPassword = passwordOpenPassword,
        };
    }

    private static Fcm? ReadFcm(CborReader reader)
    {
        if (reader.PeekState() == CborReaderState.Null)
        {
            reader.ReadNull();
            return null;
        }
        string? projectId = null, token = null;
        ReadMap(reader, key =>
        {
            switch (key)
            {
                case "ProjectId": projectId = ReadOptionalString(reader); return true;
                case "Token": token = ReadOptionalString(reader); return true;
                default: return false;
            }
        });
        // The device sets both together; an incomplete configuration is not usable.
        return projectId != null && token != null ? new Fcm(projectId, token) : null;
    }

    public static IamUser IamUser(CborReader reader)
    {
        string? username = null, displayName = null, fingerprint = null, sct = null, role = null;
        Fcm? fcm = null;
        IReadOnlyList<string>? notificationCategories = null;
        ReadMap(reader, key =>
        {
            switch (key)
            {
                case "Username": username = ReadOptionalString(reader); return true;
                case "DisplayName": displayName = ReadOptionalString(reader); return true;
                case "Fingerprint": fingerprint = ReadOptionalString(reader); return true;
                case "Sct": sct = ReadOptionalString(reader); return true;
                case "Role": role = ReadOptionalString(reader); return true;
                case "Fcm": fcm = ReadFcm(reader); return true;
                case "NotificationCategories": notificationCategories = StringArray(reader); return true;
                default: return false;
            }
        });
        return new IamUser
        {
            Username = username ?? throw new IamException("The response has no Username", IamError.CannotParseResponse),
            DisplayName = displayName,
            Fingerprint = fingerprint,
            Sct = sct,
            Role = role,
            Fcm = fcm,
            NotificationCategories = notificationCategories,
        };
    }
}
