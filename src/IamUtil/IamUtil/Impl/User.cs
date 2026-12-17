namespace Nabto.Edge.ClientIam.Impl;

using PeterO.Cbor;
using Nabto.Edge.Client;

internal class User
{

    public static async Task CreateUserAsync(Nabto.Edge.Client.IConnection connection, IamUser user)
    {
        if (user.Username == null)
        {
            throw new ArgumentException("Missing required Username.");
        }

        await CreateUserAsync(connection, user.Username);
        if (user.DisplayName != null)
        {
            await UserSettings.UpdateUserDisplayNameAsync(connection, user.Username, user.DisplayName);
        }

        if (user.Fcm != null)
        {
            if (user.Fcm.ProjectId == null || user.Fcm.Token == null)
            {
                throw new ArgumentException("If Fcm is set ProjectId and Token is required to be nonnull.");
            }
            await UserSettings.UpdateUserFcmAsync(connection, user.Username, user.Fcm.ProjectId, user.Fcm.Token);
        }

        if (user.NotificationCategories != null)
        {
            await UserSettings.UpdateUserNotificationCategoriesAsync(connection, user.Username, user.NotificationCategories);
        }

        if (user.Sct != null)
        {
            await UserSettings.UpdateUserSctAsync(connection, user.Username, user.Sct);
        }

        if (user.Password != null)
        {
            await UserSettings.UpdateUserPasswordAsync(connection, user.Username, user.Password);
        }

        if (user.Role != null)
        {
            await UserSettings.UpdateUserRoleAsync(connection, user.Username, user.Role);
        }

        if (user.Fingerprint != null)
        {
            await UserSettings.UpdateUserFingerprintAsync(connection, user.Username, user.Fingerprint);
        }
    }

    public static async Task CreateUserAsync(Nabto.Edge.Client.IConnection connection, string username)
    {
        var cbor = CBORObject.NewMap().Add("Username", username);


        var response = await connection.CoapAsync(CoapMethod.Post, "/iam/users", cbor.EncodeToBytes(), CoapContentFormat.ApplicationCbor);

        var statusCode = response.StatusCode;

        switch (statusCode)
        {
            case 409: throw IamExceptionImpl.Create(IamError.USERNAME_EXISTS, response);
            default: IamExceptionImpl.HandleDefaultCoap(response); break;
        }


    }

    public static async Task DeleteUserAsync(Nabto.Edge.Client.IConnection connection, string username)
    {
        var response = await connection.CoapAsync(CoapMethod.Delete, $"/iam/users/{username}");

        var statusCode = response.StatusCode;

        switch (statusCode)
        {
            case 404: throw IamExceptionImpl.Create(IamError.USER_DOES_NOT_EXIST, response);
            default: IamExceptionImpl.HandleDefaultCoap(response); break;
        }
    }


    private static IamUser IamUserFromCBOR(CBORObject o)
    {
        var username = o["Username"].AsString();

        var user = new IamUser { Username = username };

        var role = o["Role"];
        var sct = o["Sct"];
        var fingerprint = o["Fingerprint"];
        var displayName = o["DisplayName"];
        var notificationCategories = o["NotificationCategories"];
        var fcm = o["Fcm"];

        if (role != null)
        {
            user.Role = role.AsString();
        }

        if (sct != null)
        {
            user.Sct = sct.AsString();
        }

        if (fingerprint != null)
        {
            user.Fingerprint = fingerprint.AsString();
        }

        if (displayName != null)
        {
            user.DisplayName = displayName.AsString();
        }

        if (notificationCategories != null)
        {
            List<string> categories = new List<string>();
            foreach (CBORObject i in notificationCategories.Values)
            {
                categories.Add(i.AsString());
            }
            user.NotificationCategories = categories;
        }

        if (fcm != null)
        {
            var projectId = fcm["ProjectId"];
            var token = fcm["Token"];

            user.Fcm = new Fcm();

            if (projectId != null)
            {
                user.Fcm.ProjectId = projectId.AsString();
            }

            if (token != null)
            {
                user.Fcm.Token = token.AsString();
            }
        }

        return user;
    }

    private static async Task<IamUser> GetUserAsync(Task<CoapResponse> request)
    {
        var response = await request;
        var statusCode = response.StatusCode;

        if (statusCode == 404)
        {
            throw new IamException(IamError.USER_DOES_NOT_EXIST);
        }
        var data = IamExceptionImpl.HandleDefaultCoapCborPayload(response);

        CBORObject cborObject = CBORObject.DecodeFromBytes(data);

        IamUser iamUser = IamUserFromCBOR(cborObject);
        return iamUser;
    }

    public static async Task<IamUser> GetUserAsync(Nabto.Edge.Client.IConnection connection, string username)
    {
        return await GetUserAsync(connection.CoapAsync(CoapMethod.Get, $"/iam/users/{username}"));
    }


    public static async Task<IamUser> GetCurrentUserAsync(Nabto.Edge.Client.IConnection connection)
    {
        return await GetUserAsync(connection.CoapAsync(CoapMethod.Get, "/iam/me"));
    }

}
