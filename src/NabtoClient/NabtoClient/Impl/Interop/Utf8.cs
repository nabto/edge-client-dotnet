using System.Runtime.InteropServices;

namespace Nabto.Edge.Client.Impl.Interop;

/// <summary>Reads NUL-terminated UTF-8 strings returned by the SDK.</summary>
internal static unsafe class Utf8
{
    /// <summary>A string the SDK owns. NULL becomes the empty string.</summary>
    internal static string FromSdk(byte* s)
    {
        return s == null ? "" : Marshal.PtrToStringUTF8((IntPtr)s) ?? "";
    }

    /// <summary>A string the SDK owns, where NULL means "no value".</summary>
    internal static string? FromSdkOrNull(byte* s)
    {
        return s == null ? null : Marshal.PtrToStringUTF8((IntPtr)s);
    }

    /// <summary>A string the caller owns: read it and free it with <c>nabto_client_string_free</c>.</summary>
    internal static string FromSdkAndFree(byte* s)
    {
        try
        {
            return FromSdk(s);
        }
        finally
        {
            if (s != null)
            {
                NativeMethods.nabto_client_string_free(s);
            }
        }
    }
}
