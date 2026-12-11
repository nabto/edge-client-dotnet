# Changelog

## [Unreleased]

### Added

* `ConnectionEvent.WaitingForAttach`, emitted while a connect waits for the device to attach to the basestation (requires `IgnoreDeviceNotAttached`). Previously this event was dropped.
* Connection options `IgnoreDeviceNotAttached`, `ConnectTimeout` and `MdnsTimeout` in `ConnectionOptions`.
* `IConnection.GetDirectCandidatesChannelErrorCode()`. Classes implementing `IConnection` outside this library (e.g. test doubles) must add this method.

### Changed

* Log messages passed to the logger from `SetLogger` now include the SDK module, and the message is passed as a structured argument, so braces in SDK log messages no longer break formatting.
* Unknown connection events are logged as a warning instead of being dropped silently.

## [1.1.0] - 2026-12-10

### Changed

* Update the native Nabto Edge Client SDK libraries to 5.16.1 (previously a 2023 build).
* The Linux native libraries now require glibc 2.34 or newer (previously glibc 2.17 on x86_64 and 2.26 on ARM), as the Nabto Edge Client SDK has done since 5.15. Hosts with an older glibc (e.g. Ubuntu 20.04 and Debian 10/11) can no longer load the library.

### Added

* Error codes `CERTIFICATE_VERIFICATION_FAILED` and `RESPONSE_TOO_LARGE` in `NabtoClientError`.

## [1.0.0] - 2023-08-17

### Added

* Initial version of the Nabto Edge Client SDK wrapper for C# / .NET Core.
