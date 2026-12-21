namespace Nabto.Edge.ClientIam;

using Nabto.Edge.Client;
using Nabto.Edge.ClientIam.Impl;

/// <summary>
/// <para>Calls the CoAP IAM endpoints of a Nabto Edge Embedded SDK device over a connection: pairing,
/// device details, IAM settings and user management. It encodes and decodes the CBOR payloads and maps
/// the CoAP status codes to <see cref="IamError"/>s.</para>
///
/// <para>Read more about the important concept of pairing in the <see href="https://docs.nabto.com/developer/guides/iam/pairing.html">Nabto Edge IAM Pairing</see> guide.
/// The device's IAM configuration must allow each call and the pairing modes must be enabled at
/// runtime, see the <see href="https://docs.nabto.com/developer/guides/iam/intro.html">Nabto Edge IAM intro</see>.</para>
///
/// <para>An IamClient holds no resources of its own: it is a view of the connection, which the caller
/// connects and disposes. Usernames are escaped before they go into a request path, so any username
/// refers to exactly that user.</para>
///
/// <para>Every call throws <see cref="IamException"/> if the device rejects it or its response can't be
/// parsed, <see cref="NabtoException"/> if the CoAP request itself fails, for instance because the
/// connection is closed, and <see cref="OperationCanceledException"/> if it is cancelled. Cancelling a
/// call stops only its CoAP request, except during the password authentication of the password
/// pairings, which stops the connection. Errors only thrown by some calls are listed on them.</para>
/// </summary>
public sealed class IamClient
{
    private readonly INabtoConnection _connection;

    /// <summary>Create an IamClient for a connection.</summary>
    /// <param name="connection">The connection to the device. It must be connected before the first call.</param>
    public IamClient(INabtoConnection connection)
    {
        _connection = connection ?? throw new ArgumentNullException(nameof(connection));
    }

    /// <summary>The connection the calls are made on.</summary>
    public INabtoConnection Connection => _connection;

    private static string UserPath(string username) => "/iam/users/" + Uri.EscapeDataString(username);

    private Task<CoapResponse> CoapAsync(CoapMethod method, string path, CancellationToken cancellationToken) =>
        _connection.CoapAsync(method, path, cancellationToken: cancellationToken);

    private Task<CoapResponse> CoapAsync(CoapMethod method, string path, byte[] cbor, CancellationToken cancellationToken) =>
        _connection.CoapAsync(method, path, cbor, CoapContentFormat.ApplicationCbor, cancellationToken);

    private async Task PasswordAuthenticateAsync(string username, string password, CancellationToken cancellationToken)
    {
        try
        {
            await _connection.PasswordAuthenticateAsync(username, password, cancellationToken).ConfigureAwait(false);
        }
        catch (NabtoException e) when (e.Error == NabtoErrorCode.Unauthorized)
        {
            throw new IamException(IamError.AuthenticationError.ToString(), IamError.AuthenticationError, e);
        }
    }

    /// <summary>
    /// <para>Perform <see href="https://docs.nabto.com/developer/guides/iam/pairing.html#initial-local">Local Initial pairing</see>, assigning the default initial username configured on the device (typically "admin").</para>
    ///
    /// <para>In this mode, the initial user can be paired on the local network without providing a username or password - and
    /// only the initial user. This is a typical bootstrap scenario to pair the admin user (device owner).</para>
    /// </summary>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <exception cref="IamException"><see cref="IamError.BlockedByDeviceConfiguration"/> if the device configuration does not support local initial pairing (the <c>IAM:PairingLocalInitial</c> action
    /// is not set for the Unpaired role or the device does not support the pairing mode at all);
    /// <see cref="IamError.PairingModeDisabled"/> if the pairing mode is configured on the device but is disabled at runtime;
    /// <see cref="IamError.InitialUserAlreadyPaired"/> if the initial user was already paired.</exception>
    public async Task PairLocalInitialAsync(CancellationToken cancellationToken = default)
    {
        var response = await CoapAsync(CoapMethod.Post, "/iam/pairing/local-initial", cancellationToken).ConfigureAwait(false);
        if (response.StatusCode == 409)
        {
            throw Responses.Error(IamError.InitialUserAlreadyPaired, response);
        }
        Responses.CheckPairingStatus(response);
    }

    /// <summary>
    /// <para>Perform <see href="https://docs.nabto.com/developer/guides/iam/pairing.html#open-local">Local Open pairing</see>, requesting the specified username.</para>
    ///
    /// <para>Local open pairing uses the trusted local network (LAN) pairing mechanism. No password is required for pairing and no
    /// invitation is needed, anybody on the LAN can initiate pairing.</para>
    /// </summary>
    /// <param name="desiredUsername">Assign this username on the device if available.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <exception cref="IamException"><see cref="IamError.UsernameExists"/> if <paramref name="desiredUsername"/> is already in use on the device;
    /// <see cref="IamError.InvalidInput"/> if it is <see href="https://docs.nabto.com/developer/api-reference/coap/iam/post-users.html#request">not valid</see>;
    /// <see cref="IamError.BlockedByDeviceConfiguration"/> if the device configuration does not support local open pairing (the <c>IAM:PairingLocalOpen</c> action
    /// is not set for the Unpaired role or the device does not support the pairing mode at all);
    /// <see cref="IamError.PairingModeDisabled"/> if the pairing mode is configured on the device but is disabled at runtime.</exception>
    public async Task PairLocalOpenAsync(string desiredUsername, CancellationToken cancellationToken = default)
    {
        var payload = Cbor.TextMap(("Username", desiredUsername));
        var response = await CoapAsync(CoapMethod.Post, "/iam/pairing/local-open", payload, cancellationToken).ConfigureAwait(false);
        Responses.CheckPairingStatus(response);
    }

    /// <summary>
    /// <para>Perform <see href="https://docs.nabto.com/developer/guides/iam/pairing.html#open-password">Password Open pairing</see>, requesting the specified username and authenticating using the specified password.</para>
    ///
    /// <para>In this mode a device has a common password shared by all users that is used for pairing. The user can choose any
    /// username as long as it is not already in use on the device.</para>
    /// </summary>
    /// <param name="desiredUsername">Assign this username on the device if available.</param>
    /// <param name="password">The common (not user-specific) password for Password Open pairing.</param>
    /// <param name="cancellationToken">Cancels the call. Cancelling it while the password is being authenticated stops
    /// the connection, because the SDK can't stop an authentication alone; the connection can't be used afterwards.</param>
    /// <exception cref="IamException"><see cref="IamError.AuthenticationError"/> if the password is wrong;
    /// <see cref="IamError.UsernameExists"/> if <paramref name="desiredUsername"/> is already in use on the device;
    /// <see cref="IamError.InvalidInput"/> if it is <see href="https://docs.nabto.com/developer/api-reference/coap/iam/post-users.html#request">not valid</see>;
    /// <see cref="IamError.BlockedByDeviceConfiguration"/> if the device configuration does not support password open pairing (the <c>IAM:PairingPasswordOpen</c> action
    /// is not set for the Unpaired role or the device does not support the pairing mode at all);
    /// <see cref="IamError.PairingModeDisabled"/> if the pairing mode is configured on the device but is disabled at runtime.</exception>
    /// <exception cref="NabtoException"><see cref="NabtoErrorCode.TooManyRequests"/> after too many wrong passwords; try again later.</exception>
    public async Task PairPasswordOpenAsync(string desiredUsername, string password, CancellationToken cancellationToken = default)
    {
        await PasswordAuthenticateAsync("", password, cancellationToken).ConfigureAwait(false);
        var payload = Cbor.TextMap(("Username", desiredUsername));
        var response = await CoapAsync(CoapMethod.Post, "/iam/pairing/password-open", payload, cancellationToken).ConfigureAwait(false);
        Responses.CheckPairingStatus(response);
    }

    /// <summary>
    /// <para>Perform <see href="https://docs.nabto.com/developer/guides/iam/pairing.html#invite">Password Invite pairing</see>,
    /// authenticating with a username and password which an administrator has created on the device.</para>
    /// </summary>
    /// <param name="username">Username of the invited user.</param>
    /// <param name="password">Password of the invited user.</param>
    /// <param name="cancellationToken">Cancels the call. Cancelling it while the password is being authenticated stops
    /// the connection, because the SDK can't stop an authentication alone; the connection can't be used afterwards.</param>
    /// <exception cref="IamException"><see cref="IamError.AuthenticationError"/> if the username or password is wrong;
    /// <see cref="IamError.BlockedByDeviceConfiguration"/> if the device configuration does not support password invite pairing (the <c>IAM:PairingPasswordInvite</c> action
    /// is not set for the Unpaired role or the device does not support the pairing mode at all);
    /// <see cref="IamError.PairingModeDisabled"/> if the pairing mode is configured on the device but is disabled at runtime.</exception>
    /// <exception cref="NabtoException"><see cref="NabtoErrorCode.TooManyRequests"/> after too many wrong passwords; try again later.</exception>
    public async Task PairPasswordInviteAsync(string username, string password, CancellationToken cancellationToken = default)
    {
        await PasswordAuthenticateAsync(username, password, cancellationToken).ConfigureAwait(false);
        var response = await CoapAsync(CoapMethod.Post, "/iam/pairing/password-invite", cancellationToken).ConfigureAwait(false);
        Responses.CheckPairingStatus(response);
    }

    /// <summary>Get device information which normally does not require a paired user, including the pairing modes available on this connection.</summary>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The device details.</returns>
    /// <exception cref="IamException"><see cref="IamError.Forbidden"/> if the device configuration does not allow it (the <c>IAM:GetPairing</c> action is not set for the role);
    /// <see cref="IamError.IamNotSupported"/> if the device does not support Nabto Edge IAM.</exception>
    public async Task<DeviceDetails> GetDeviceDetailsAsync(CancellationToken cancellationToken = default)
    {
        var response = await CoapAsync(CoapMethod.Get, "/iam/pairing", cancellationToken).ConfigureAwait(false);
        return Responses.Decode(response, Cbor.DeviceDetails);
    }

    /// <summary>Set the device's friendly name.</summary>
    /// <param name="friendlyName">The friendly name.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <exception cref="IamException"><see cref="IamError.InvalidInput"/> if the name is not valid; <see cref="IamError.Forbidden"/> if the user is not allowed to do it.</exception>
    public async Task UpdateDeviceFriendlyNameAsync(string friendlyName, CancellationToken cancellationToken = default)
    {
        var response = await CoapAsync(CoapMethod.Put, "/iam/device-info/friendly-name", Cbor.Text(friendlyName), cancellationToken).ConfigureAwait(false);
        Responses.CheckStatus(response);
    }

    /// <summary>Get the device's IAM configuration. It may differ from what is available to this connection, which <see cref="GetDeviceDetailsAsync"/> returns.</summary>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The IAM settings.</returns>
    /// <exception cref="IamException"><see cref="IamError.Forbidden"/> if the user is not allowed to do it.</exception>
    public async Task<IamSettings> GetIamSettingsAsync(CancellationToken cancellationToken = default)
    {
        var response = await CoapAsync(CoapMethod.Get, "/iam/settings", cancellationToken).ConfigureAwait(false);
        return Responses.Decode(response, Cbor.IamSettings);
    }

    private async Task UpdateIamSettingAsync(string setting, bool enabled, CancellationToken cancellationToken)
    {
        var response = await CoapAsync(CoapMethod.Put, $"/iam/settings/{setting}", Cbor.Boolean(enabled), cancellationToken).ConfigureAwait(false);
        Responses.CheckStatus(response);
    }

    /// <summary>Enable or disable Password Open pairing on the device.</summary>
    /// <param name="enabled">Whether the pairing mode is enabled.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <exception cref="IamException"><see cref="IamError.Forbidden"/> if the user is not allowed to do it.</exception>
    public Task UpdateIamSettingsPasswordOpenPairingAsync(bool enabled, CancellationToken cancellationToken = default) =>
        UpdateIamSettingAsync("password-open-pairing", enabled, cancellationToken);

    /// <summary>Enable or disable Password Invite pairing on the device.</summary>
    /// <param name="enabled">Whether the pairing mode is enabled.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <exception cref="IamException"><see cref="IamError.Forbidden"/> if the user is not allowed to do it.</exception>
    public Task UpdateIamSettingsPasswordInvitePairingAsync(bool enabled, CancellationToken cancellationToken = default) =>
        UpdateIamSettingAsync("password-invite-pairing", enabled, cancellationToken);

    /// <summary>Enable or disable Local Open pairing on the device.</summary>
    /// <param name="enabled">Whether the pairing mode is enabled.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <exception cref="IamException"><see cref="IamError.Forbidden"/> if the user is not allowed to do it.</exception>
    public Task UpdateIamSettingsLocalOpenPairingAsync(bool enabled, CancellationToken cancellationToken = default) =>
        UpdateIamSettingAsync("local-open-pairing", enabled, cancellationToken);

    /// <summary>Get the <see href="https://docs.nabto.com/developer/guides/iam/intro.html">roles</see> available on the device.</summary>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The role names.</returns>
    /// <exception cref="IamException"><see cref="IamError.Forbidden"/> if the user is not allowed to do it.</exception>
    public async Task<IReadOnlyList<string>> GetRolesAsync(CancellationToken cancellationToken = default)
    {
        var response = await CoapAsync(CoapMethod.Get, "/iam/roles", cancellationToken).ConfigureAwait(false);
        return Responses.Decode(response, Cbor.StringArray);
    }

    /// <summary>Get the <see href="https://docs.nabto.com/developer/guides/push/intro.html">push notification categories</see> available on the device.</summary>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The category names.</returns>
    /// <exception cref="IamException"><see cref="IamError.Forbidden"/> if the user is not allowed to do it.</exception>
    public async Task<IReadOnlyList<string>> GetNotificationCategoriesAsync(CancellationToken cancellationToken = default)
    {
        var response = await CoapAsync(CoapMethod.Get, "/iam/notification-categories", cancellationToken).ConfigureAwait(false);
        return Responses.Decode(response, Cbor.StringArray);
    }

    private static IamUser DecodeUser(CoapResponse response)
    {
        if (response.StatusCode == 404)
        {
            throw Responses.Error(IamError.UserDoesNotExist, response);
        }
        return Responses.Decode(response, Cbor.IamUser);
    }

    /// <summary>Get the user this connection is paired as.</summary>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The user.</returns>
    /// <exception cref="IamException"><see cref="IamError.UserDoesNotExist"/> if the connection is not paired; <see cref="IamError.Forbidden"/> if the user is not allowed to do it.</exception>
    public async Task<IamUser> GetCurrentUserAsync(CancellationToken cancellationToken = default)
    {
        var response = await CoapAsync(CoapMethod.Get, "/iam/me", cancellationToken).ConfigureAwait(false);
        return DecodeUser(response);
    }

    /// <summary>Get a user.</summary>
    /// <param name="username">The username.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The user.</returns>
    /// <exception cref="IamException"><see cref="IamError.UserDoesNotExist"/> if the user does not exist; <see cref="IamError.Forbidden"/> if the user is not allowed to do it.</exception>
    public async Task<IamUser> GetUserAsync(string username, CancellationToken cancellationToken = default)
    {
        var response = await CoapAsync(CoapMethod.Get, UserPath(username), cancellationToken).ConfigureAwait(false);
        return DecodeUser(response);
    }

    /// <summary>
    /// The key in <see cref="Exception.Data"/> of the exception thrown by <see cref="CreateUserAsync"/>
    /// under which the exception of a failed rollback is stored.
    /// </summary>
    public const string RollbackFailureKey = "Nabto.Edge.ClientIam.RollbackFailure";

    /// <summary>
    /// <para>Create a user. The device creates the user from the username; every other property which is set
    /// is then set with its own request, in the order display name, FCM, notification categories,
    /// SCT, password, role and fingerprint.</para>
    ///
    /// <para>If setting a property fails or the call is cancelled after the user was created, the user is
    /// deleted again, so a failed call leaves no half-created user, and the original exception is
    /// rethrown. The deletion is not cancellable. If it fails too, the user is left on the device and
    /// the exception of the deletion is stored in the thrown exception's <see cref="Exception.Data"/>
    /// under <see cref="RollbackFailureKey"/>.</para>
    /// </summary>
    /// <param name="user">The user to create.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <exception cref="IamException"><see cref="IamError.UsernameExists"/> if the username is in use;
    /// <see cref="IamError.UserOrRoleDoesNotExist"/> if the role does not exist;
    /// <see cref="IamError.FingerprintInUse"/> if another user has the fingerprint;
    /// <see cref="IamError.InvalidInput"/> if a value is not valid;
    /// <see cref="IamError.Forbidden"/> if the user is not allowed to do it.</exception>
    public async Task CreateUserAsync(IamUser user, CancellationToken cancellationToken = default)
    {
        var payload = Cbor.TextMap(("Username", user.Username));
        var response = await CoapAsync(CoapMethod.Post, "/iam/users", payload, cancellationToken).ConfigureAwait(false);
        if (response.StatusCode == 409)
        {
            throw Responses.Error(IamError.UsernameExists, response);
        }
        Responses.CheckStatus(response);

        try
        {
            await SetUserPropertiesAsync(user, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception e)
        {
            try
            {
                await DeleteUserAsync(user.Username, CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception rollbackFailure)
            {
                e.Data[RollbackFailureKey] = rollbackFailure;
            }
            throw;
        }
    }

    private async Task SetUserPropertiesAsync(IamUser user, CancellationToken cancellationToken)
    {
        if (user.DisplayName != null)
        {
            await UpdateUserDisplayNameAsync(user.Username, user.DisplayName, cancellationToken).ConfigureAwait(false);
        }
        if (user.Fcm != null)
        {
            await UpdateUserFcmAsync(user.Username, user.Fcm.ProjectId, user.Fcm.Token, cancellationToken).ConfigureAwait(false);
        }
        if (user.NotificationCategories != null)
        {
            await UpdateUserNotificationCategoriesAsync(user.Username, user.NotificationCategories, cancellationToken).ConfigureAwait(false);
        }
        if (user.Sct != null)
        {
            await UpdateUserSctAsync(user.Username, user.Sct, cancellationToken).ConfigureAwait(false);
        }
        if (user.Password != null)
        {
            await UpdateUserPasswordAsync(user.Username, user.Password, cancellationToken).ConfigureAwait(false);
        }
        if (user.Role != null)
        {
            await UpdateUserRoleAsync(user.Username, user.Role, cancellationToken).ConfigureAwait(false);
        }
        if (user.Fingerprint != null)
        {
            await UpdateUserFingerprintAsync(user.Username, user.Fingerprint, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>Delete a user.</summary>
    /// <param name="username">The username.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <exception cref="IamException"><see cref="IamError.UserDoesNotExist"/> if the user does not exist; <see cref="IamError.Forbidden"/> if the user is not allowed to do it.</exception>
    public async Task DeleteUserAsync(string username, CancellationToken cancellationToken = default)
    {
        var response = await CoapAsync(CoapMethod.Delete, UserPath(username), cancellationToken).ConfigureAwait(false);
        if (response.StatusCode == 404)
        {
            throw Responses.Error(IamError.UserDoesNotExist, response);
        }
        Responses.CheckStatus(response);
    }

    // PUT /iam/users/{username}/{setting}. A 404 is on404 if given, else UserDoesNotExist; a 409 is on409 if given.
    private async Task UpdateUserSettingAsync(string username, string setting, byte[] value, CancellationToken cancellationToken,
        IamError? on404 = null, IamError? on409 = null)
    {
        var response = await CoapAsync(CoapMethod.Put, UserPath(username) + "/" + setting, value, cancellationToken).ConfigureAwait(false);
        switch (response.StatusCode)
        {
            case 404: throw Responses.Error(on404 ?? IamError.UserDoesNotExist, response);
            case 409 when on409 is { } conflict: throw Responses.Error(conflict, response);
        }
        Responses.CheckStatus(response);
    }

    /// <summary>Set a user's public key fingerprint, for instance done by an administrator to pair another user with the device.</summary>
    /// <param name="username">The username.</param>
    /// <param name="fingerprint">The fingerprint.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <exception cref="IamException"><see cref="IamError.UserDoesNotExist"/> if the user does not exist;
    /// <see cref="IamError.FingerprintInUse"/> if another user has the fingerprint;
    /// <see cref="IamError.InvalidInput"/> if it is not a valid fingerprint;
    /// <see cref="IamError.Forbidden"/> if the user is not allowed to do it.</exception>
    public Task UpdateUserFingerprintAsync(string username, string fingerprint, CancellationToken cancellationToken = default) =>
        UpdateUserSettingAsync(username, "fingerprint", Cbor.Text(fingerprint), cancellationToken, on409: IamError.FingerprintInUse);

    /// <summary>Set a user's pairing password, for instance done by an administrator to invite a new user.</summary>
    /// <param name="username">The username.</param>
    /// <param name="password">The password.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <exception cref="IamException"><see cref="IamError.UserDoesNotExist"/> if the user does not exist; <see cref="IamError.Forbidden"/> if the user is not allowed to do it.</exception>
    public Task UpdateUserPasswordAsync(string username, string password, CancellationToken cancellationToken = default) =>
        UpdateUserSettingAsync(username, "password", Cbor.Text(password), cancellationToken);

    /// <summary>Set a user's IAM <see href="https://docs.nabto.com/developer/guides/iam/intro.html">role</see>.</summary>
    /// <param name="username">The username.</param>
    /// <param name="role">The role.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <exception cref="IamException"><see cref="IamError.UserOrRoleDoesNotExist"/> if the user or the role does not exist; <see cref="IamError.Forbidden"/> if the user is not allowed to do it.</exception>
    public Task UpdateUserRoleAsync(string username, string role, CancellationToken cancellationToken = default) =>
        UpdateUserSettingAsync(username, "role", Cbor.Text(role), cancellationToken, on404: IamError.UserOrRoleDoesNotExist);

    /// <summary>Set a user's <see href="https://docs.nabto.com/developer/guides/security/token_based_access_control.html#sct-intro">Server Connect Token</see> (SCT).</summary>
    /// <param name="username">The username.</param>
    /// <param name="sct">The Server Connect Token.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <exception cref="IamException"><see cref="IamError.UserDoesNotExist"/> if the user does not exist; <see cref="IamError.Forbidden"/> if the user is not allowed to do it.</exception>
    public Task UpdateUserSctAsync(string username, string sct, CancellationToken cancellationToken = default) =>
        UpdateUserSettingAsync(username, "sct", Cbor.Text(sct), cancellationToken);

    /// <summary>Rename a user.</summary>
    /// <param name="username">The current username.</param>
    /// <param name="newUsername">The new username.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <exception cref="IamException"><see cref="IamError.UserDoesNotExist"/> if the user does not exist;
    /// <see cref="IamError.UsernameExists"/> if the new username is in use;
    /// <see cref="IamError.Forbidden"/> if the user is not allowed to do it.</exception>
    public Task UpdateUserUsernameAsync(string username, string newUsername, CancellationToken cancellationToken = default) =>
        UpdateUserSettingAsync(username, "username", Cbor.Text(newUsername), cancellationToken, on409: IamError.UsernameExists);

    /// <summary>Set a user's display name.</summary>
    /// <param name="username">The username.</param>
    /// <param name="displayName">The display name.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <exception cref="IamException"><see cref="IamError.UserDoesNotExist"/> if the user does not exist; <see cref="IamError.Forbidden"/> if the user is not allowed to do it.</exception>
    public Task UpdateUserDisplayNameAsync(string username, string displayName, CancellationToken cancellationToken = default) =>
        UpdateUserSettingAsync(username, "display-name", Cbor.Text(displayName), cancellationToken);

    /// <summary>Set a user's <see href="https://docs.nabto.com/developer/guides/push/intro.html">FCM</see> configuration.</summary>
    /// <param name="username">The username.</param>
    /// <param name="fcmProjectId">The FCM project id from the Firebase configuration.</param>
    /// <param name="fcmToken">The FCM registration token of the client.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <exception cref="IamException"><see cref="IamError.UserDoesNotExist"/> if the user does not exist; <see cref="IamError.Forbidden"/> if the user is not allowed to do it.</exception>
    public Task UpdateUserFcmAsync(string username, string fcmProjectId, string fcmToken, CancellationToken cancellationToken = default)
    {
        var fcm = Cbor.TextMap(("ProjectId", fcmProjectId), ("Token", fcmToken));
        return UpdateUserSettingAsync(username, "fcm", fcm, cancellationToken);
    }

    /// <summary>Set the <see href="https://docs.nabto.com/developer/guides/push/intro.html">push notification categories</see> a user is subscribed to.</summary>
    /// <param name="username">The username.</param>
    /// <param name="categories">The categories, which must exist on the device.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <exception cref="IamException"><see cref="IamError.UserDoesNotExist"/> if the user does not exist;
    /// <see cref="IamError.InvalidInput"/> if a category does not exist;
    /// <see cref="IamError.Forbidden"/> if the user is not allowed to do it.</exception>
    public Task UpdateUserNotificationCategoriesAsync(string username, IEnumerable<string> categories, CancellationToken cancellationToken = default)
    {
        return UpdateUserSettingAsync(username, "notification-categories", Cbor.TextArray(categories), cancellationToken);
    }
}
