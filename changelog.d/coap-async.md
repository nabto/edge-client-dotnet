### Breaking changes
 * CoAP requests are one call: `INabtoConnection.CoapAsync(method, path, payload,
   contentFormat, cancellationToken)` returns a `CoapResponse` record with
   `StatusCode`, `ContentFormat` (null if the response has none) and `Payload`
   (empty if the response has none). The response is copied when the request
   completes, so it stays valid after the connection is disposed.
   `IConnection.CreateCoapRequest()`, `ICoapRequest` and `ICoapResponse` are
   removed.
 * * The method is the `CoapMethod` enum instead of a string.
 * * `CoapContentFormat` is an enum with PascalCase members (e.g.
     `CoapContentFormat.ApplicationCbor`) instead of mutable `public static
     ushort` fields. Other formats are written as a cast, e.g.
     `(CoapContentFormat)11542`.
 * * A payload without a content format throws `ArgumentException`.

### Added
 * Cancellation of CoAP requests: cancelling the token stops the request, and
   `CoapAsync` throws `OperationCanceledException`. This replaces
   `ICoapRequest.Stop()`.

### Bug fixes
 * IamUtil no longer leaves its CoAP requests to the finalizer; each request is
   freed when it completes.
