### Breaking changes
 * The library targets .NET 10 (`net10.0`) instead of .NET 7, which is out of
   support. Apps which reference it must target `net10.0` or later.

### Added
 * The client library is marked as trim- and AOT-compatible
   (`IsAotCompatible`): the JSON of connection options and mDNS TXT items is
   source-generated instead of using reflection, and a native AOT app using it
   publishes without warnings. The IAM library's own code is marked too, but its
   CBOR dependency (PeterO.Cbor) still produces trim warnings.
