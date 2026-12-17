namespace Nabto.Edge.Client.Impl;

internal static class NabtoExceptionFactory
{
    internal static Exception Create(int ec)
    {
        var exception = new NabtoException(ec);
        if (ec == ErrorCodes.InvalidArgument)
        {
            // A caller error, so the .NET exception for that; the SDK error stays available as the inner exception.
            return new ArgumentException(exception.Message, exception);
        }
        return exception;
    }
}
