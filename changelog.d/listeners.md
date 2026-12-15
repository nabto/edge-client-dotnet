### Changed
 * `IMdnsScanner.Start()` throws `InvalidOperationException` when the scanner has
   already been started; create a new scanner to scan again.

### Bug fixes
 * An exception thrown by an mDNS result handler no longer ends the process. It
   is logged (when a logger is set), and the scan goes on.
 * An exception thrown by a `ConnectionEventHandlers` handler no longer stops
   the delivery of later connection events. It is logged (when a logger is set).
 * A CoAP request keeps its connection alive. Before, a connection which the
   application no longer referenced could be collected while its request was
   in use, and the request then failed with `STOPPED`.
 * mDNS scanners and connection event listeners free their native listener on
   every way out, including when the connection was collected, and an mDNS
   scanner which is never started allocates nothing native.
