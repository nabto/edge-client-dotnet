namespace Nabto.Edge.ClientIam.Impl;

using PeterO.Cbor;
using Nabto.Edge.Client;

internal class Pairing
{
    private static void HandlePairingResponse(CoapResponse response)
    {
        var statusCode = response.StatusCode;

        switch (statusCode)
        {
            case 201: break;
            case 400: throw IamExceptionImpl.Create(IamError.INVALID_INPUT, response);
            case 403: throw IamExceptionImpl.Create(IamError.BLOCKED_BY_DEVICE_CONFIGURATION, response);
            case 404: throw IamExceptionImpl.Create(IamError.PAIRING_MODE_DISABLED, response);
            case 409: throw IamExceptionImpl.Create(IamError.USERNAME_EXISTS, response);
            default: throw IamExceptionImpl.Create(IamError.FAILED, response, statusCode);
        }
    }

    public static async Task PairLocalInitialAsync(Nabto.Edge.Client.IConnection connection)
    {
        var response = await connection.CoapAsync(CoapMethod.Post, "/iam/pairing/local-initial");

        var statusCode = response.StatusCode;
        if (statusCode == 409)
        {
            throw new IamException(IamError.INITIAL_USER_ALREADY_PAIRED);
        }

        HandlePairingResponse(response);
    }

    public static async Task PairLocalOpenAsync(Nabto.Edge.Client.IConnection connection, string desiredUsername)
    {

        var cbor = CBORObject.NewMap().Add("Username", desiredUsername);


        var response = await connection.CoapAsync(CoapMethod.Post, "/iam/pairing/local-open", cbor.EncodeToBytes(), CoapContentFormat.ApplicationCbor);

        HandlePairingResponse(response);
    }

    public static async Task PairPasswordInviteAsync(Nabto.Edge.Client.IConnection connection, string username, string password)
    {
        try
        {
            await connection.PasswordAuthenticateAsync(username, password);
        }
        catch (NabtoException e)
        {
            if (e.Error == NabtoErrorCode.Unauthorized)
            {
                throw new IamException(IamError.AUTHENTICATION_ERROR);
            }
            throw;
        }

        var response = await connection.CoapAsync(CoapMethod.Post, "/iam/pairing/password-invite");
        HandlePairingResponse(response);
    }

    public static async Task PairPasswordOpenAsync(Nabto.Edge.Client.IConnection connection, string desiredUsername, string password)
    {
        try
        {
            await connection.PasswordAuthenticateAsync("", password);
        }
        catch (NabtoException e)
        {
            if (e.Error == NabtoErrorCode.Unauthorized)
            {
                throw new IamException(IamError.AUTHENTICATION_ERROR);
            }
            throw;
        }


        var cbor = CBORObject.NewMap().Add("Username", desiredUsername);


        var response = await connection.CoapAsync(CoapMethod.Post, "/iam/pairing/password-open", cbor.EncodeToBytes(), CoapContentFormat.ApplicationCbor);
        HandlePairingResponse(response);
    }
}
