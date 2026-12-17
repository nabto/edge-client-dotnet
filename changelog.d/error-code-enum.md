### Breaking changes
 * Error codes are the `NabtoErrorCode` enum (PascalCase, e.g.
   `NabtoErrorCode.NoChannels`) instead of the mutable `public static int`
   fields of `NabtoClientError`, which is removed.
 * * `NabtoException.ErrorCode` (an `int`) is replaced by
     `NabtoException.Error` (a `NabtoErrorCode`). `NabtoException.NativeErrorCode`
     has the SDK's value, which identifies codes from a newer SDK that the enum
     doesn't know (those are `NabtoErrorCode.Unknown`).
 * * `IConnection.GetLocalChannelErrorCode()`, `GetRemoteChannelErrorCode()` and
     `GetDirectCandidatesChannelErrorCode()` return a `NabtoErrorCode`.
 * * `NabtoClientError.GetErrorMessage()` and `GetErrorString()` are removed: the
     message of a `NabtoException` is the SDK's description of the error.
 * * `new NabtoException(int)` is replaced by `new NabtoException(NabtoErrorCode)`.

### Added
 * `NabtoEdgeException`, the base class of `NabtoException` and
   `AllocationException`, so every Nabto failure can be caught in one place.

### Bug fixes
 * An invalid argument rejected by the SDK throws an `ArgumentException` with the
   SDK's message, and the `NabtoException` as its inner exception, instead of an
   `ArgumentException` without a message.
