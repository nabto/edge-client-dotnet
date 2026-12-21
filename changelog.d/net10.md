### Breaking changes
 * The library targets .NET 10 (`net10.0`) instead of .NET 7, which is out of
   support. Apps which reference it must target `net10.0` or later.

### Added
 * The libraries are marked as trim- and AOT-compatible (`IsAotCompatible`):
   the JSON of connection options and mDNS TXT items is source-generated instead
   of using reflection, and a native AOT app using both publishes without
   warnings.
