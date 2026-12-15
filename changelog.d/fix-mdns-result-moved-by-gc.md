### Security
 * Fixed memory corruption in the mDNS scanner. The SDK wrote each result
   pointer to a managed field after the call which passed its address had
   returned, and the garbage collector could move that field in the meantime.
   The scanner then read a stale or freed result and could crash. Severity is
   low: the result data can't be controlled this way, but devices on the local
   network decide how often results arrive, and so how likely the crash is.
