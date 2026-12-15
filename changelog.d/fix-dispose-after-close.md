### Bug fixes
 * Fixed a crash when a connection was disposed right after `CloseAsync()`.
   Closing ends the connection's event listener, which frees it, and disposing
   could stop the listener while it was being freed.
