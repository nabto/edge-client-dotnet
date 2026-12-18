namespace Nabto.Edge.ClientIam;

using Nabto.Edge.Client;

/// <summary>
/// An IAM operation failed: the device rejected it, or its response could not be parsed. Failures of
/// the connection itself are thrown as <see cref="NabtoException"/>; both derive from
/// <see cref="NabtoEdgeException"/>.
/// </summary>
public class IamException : NabtoEdgeException
{
    /// <summary>Why the operation failed.</summary>
    public IamError Error { get; }

    /// <summary>Create an exception for an IAM error.</summary>
    /// <param name="error">The error.</param>
    public IamException(IamError error)
        : base(error.ToString())
    {
        Error = error;
    }

    /// <summary>Create an exception for an IAM error.</summary>
    /// <param name="message">A description of the failure.</param>
    /// <param name="error">The error.</param>
    /// <param name="innerException">The exception which caused this one, if any.</param>
    public IamException(string message, IamError error, Exception? innerException = null)
        : base(message, innerException)
    {
        Error = error;
    }
}
