### Bug fixes
 * `IamClient.CreateUserAsync()` no longer leaves a half-created user when
   setting one of its properties fails or the call is cancelled: the user is
   deleted again and the original exception is rethrown. If the deletion fails
   too, its exception is in the thrown exception's `Data` under
   `IamClient.RollbackFailureKey`.
