### Changed
 * The IAM library uses Microsoft's `System.Formats.Cbor` instead of
   `PeterO.Cbor`, which is not trim-safe. Responses are decoded as before:
   unknown keys are skipped, and malformed CBOR, data after the CBOR value or a
   value of the wrong type is `IamError.CannotParseResponse`.
