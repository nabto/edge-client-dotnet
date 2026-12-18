### Breaking changes
 * The static `IamUtil` class is replaced by `IamClient`, created for a
   connection with `new IamClient(connection)`. Its methods are those of
   `IamUtil` without the connection parameter, e.g.
   `IamUtil.GetCurrentUserAsync(connection)` becomes
   `new IamClient(connection).GetCurrentUserAsync()`. Every method takes a
   `CancellationToken`.
 * `IamUser`, `DeviceDetails` and `IamSettings` are records with init-only
   properties. `IamUser.Username` is required. `Fcm` is a positional record,
   `new Fcm(projectId, token)`; a user whose FCM configuration lacks either
   value is returned with `Fcm` null.
 * * `DeviceDetails.Modes` is an `IReadOnlySet<PairingMode>`, and the user's
     `NotificationCategories`, `GetRolesAsync()` and
     `GetNotificationCategoriesAsync()` are `IReadOnlyList<string>`.
 * `IamError` and `PairingMode` have PascalCase members, e.g.
   `IamError.UsernameExists` and `PairingMode.LocalOpen`.
   `USER_OR_ROLE_DOES_NOT_EXISTS` is renamed `UserOrRoleDoesNotExist`.
 * `IamException` derives from `NabtoEdgeException`, so IAM and SDK failures can
   be caught in one place. It has a constructor with an inner exception.

### Bug fixes
 * Usernames are escaped before they go into a request path, so the username
   `a/role` refers to that user instead of calling the `/role` endpoint of user
   `a`.
 * Malformed CBOR in a response, a missing `Username` and values of the wrong
   type throw `IamException` with `IamError.CannotParseResponse` instead of
   exceptions from the CBOR library. The cause is the inner exception.

### Removed
 * The unused `Dahomey.Cbor` package reference of the IAM library.
