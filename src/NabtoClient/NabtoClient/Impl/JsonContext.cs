using System.Text.Json.Serialization;

namespace Nabto.Edge.Client.Impl;

// Source-generated JSON for the SDK's JSON strings, so serialization needs no reflection and works
// when the app is trimmed or compiled ahead of time. Null options are left out, so they keep the
// SDK's value.
[JsonSourceGenerationOptions(DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(ConnectionOptions))]
[JsonSerializable(typeof(Dictionary<string, string>))]
internal partial class JsonContext : JsonSerializerContext
{
}
