using Nabto.Edge.Client.Impl;

namespace Nabto.Edge.Client;

/// <summary>
/// Base class of the exceptions thrown by the Nabto Edge libraries, so callers can catch any Nabto
/// failure in one place.
/// </summary>
public abstract class NabtoEdgeException : Exception
{
    /// <summary>Create an exception with a message.</summary>
    /// <param name="message">The message.</param>
    /// <param name="innerException">The exception which caused this one, if any.</param>
    protected NabtoEdgeException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}

/// <summary>
/// An operation of the Nabto Edge Client SDK failed. The message is the SDK's description of the error.
/// </summary>
public class NabtoException : NabtoEdgeException
{
    /// <summary>The SDK error code.</summary>
    public NabtoErrorCode Error { get; }

    /// <summary>
    /// The SDK's own value of the error code. It identifies the error when <see cref="Error"/> is
    /// <see cref="NabtoErrorCode.Unknown"/> because the SDK is newer than this wrapper.
    /// </summary>
    public int NativeErrorCode { get; }

    /// <summary>Create an exception for an SDK error code, for instance in a test double.</summary>
    /// <param name="error">The error.</param>
    public NabtoException(NabtoErrorCode error)
        : this(ErrorCodes.ToNative(error))
    {
    }

    internal NabtoException(int nativeErrorCode)
        : base(ErrorCodes.Message(nativeErrorCode))
    {
        NativeErrorCode = nativeErrorCode;
        Error = ErrorCodes.ToPublic(nativeErrorCode);
    }
}

/// <summary>
/// The Nabto Edge Client SDK could not allocate an object. This is most likely due to memory exhaustion.
/// </summary>
public class AllocationException : NabtoEdgeException
{
    /// <summary>Create an AllocationException.</summary>
    /// <param name="message">What could not be allocated.</param>
    public AllocationException(string message) :
        base(message)
    {
    }
}
