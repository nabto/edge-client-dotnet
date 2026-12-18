namespace Nabto.Edge.ClientIam;

/// <summary>Why an IAM operation failed, see <see cref="IamException.Error"/>.</summary>
public enum IamError
{
    /// <summary>The device configuration does not support the requested operation.</summary>
    BlockedByDeviceConfiguration,

    /// <summary>If the initial user was already paired when attempting to perform an initial pairing scenario.</summary>
    InitialUserAlreadyPaired,

    /// <summary>The operation referenced a user on the device that does not exist.</summary>
    UserDoesNotExist,

    /// <summary>The operation referenced a user or role which does not exist.</summary>
    UserOrRoleDoesNotExist,

    /// <summary>The operation referenced a role on the device that does not exist.</summary>
    RoleDoesNotExist,

    /// <summary>The operation requested creating a user or assigning a username that was already in use on the device.</summary>
    UsernameExists,

    /// <summary>Specified input is invalid on the device, see the specific endpoint document for restrictions on input, e.g.
    /// https://docs.nabto.com/developer/api-reference/coap/iam/post-users.html#request.</summary>
    InvalidInput,

    /// <summary>The requested pairing mode is disabled on the device.</summary>
    PairingModeDisabled,

    /// <summary>The embedded device does not provide a Nabto Edge IAM implementation.</summary>
    IamNotSupported,

    /// <summary>The client could not be authenticated towards the device using the specified credentials.</summary>
    AuthenticationError,

    /// <summary>The client is not allowed to do the requested operation. Improve the Authentication of the client or change the authorization requirements in the device.</summary>
    Forbidden,

    /// <summary>A fingerprint is already in use for another user so it cannot be set on the current user.</summary>
    FingerprintInUse,

    /// <summary>The response cannot be parsed: it is not CBOR, or a required value is missing or has the wrong type.</summary>
    CannotParseResponse,

    /// <summary>Something unspecified failed.</summary>
    Failed
}
