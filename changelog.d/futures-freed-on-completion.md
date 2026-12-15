### Bug fixes
 * The native futures of `ConnectAsync`, `CloseAsync`, `PasswordAuthenticateAsync`
   and of stream and tunnel operations are freed as soon as the operation
   completes. Before, they were only freed when the garbage collector ran.
