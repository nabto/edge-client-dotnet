### Bug fixes
 * An exception thrown by a connection event handler (`StateChanged`) no longer
   stops the delivery of later connection events. It is logged (when a logger
   factory is set).
 * A CoAP request keeps its connection alive. Before, a connection which the
   application no longer referenced could be collected while its request was
   in use, and the request then failed with `STOPPED`.
 * mDNS scans and connection event listeners free their native listener on
   every way out, including when the connection was collected.
