### Breaking changes
 * mDNS scans are an async sequence: `INabtoClient.ScanMdnsAsync(subtype,
   cancellationToken)` returns `IAsyncEnumerable<MdnsResult>`. The scan runs
   while it is enumerated; leave the `await foreach` or cancel the token to stop
   it. `INabtoClient.CreateMdnsScanner()` and `IMdnsScanner` (`Start`, `Stop`,
   `Handlers`) are removed.
 * * `MdnsResult` is an immutable record. `ProductId` and `DeviceId` are null,
     not empty, when the device doesn't announce them. `TxtItems` is an
     `IReadOnlyDictionary<string, string>`, empty instead of null when there are
     none.
 * * `MdnsResult.MdnsAction` is the top-level enum `MdnsAction` with the
     members `Add`, `Update` and `Remove`.
