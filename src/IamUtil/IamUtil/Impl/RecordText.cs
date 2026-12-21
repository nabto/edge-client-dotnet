namespace Nabto.Edge.ClientIam.Impl;

using System.Text;

/// <summary>
/// The text of a record with secrets, for its PrintMembers: the compiler-generated ToString() would
/// print the secrets, and records end up in logs and exception messages.
/// </summary>
internal static class RecordText
{
    internal const string Redacted = "[redacted]";

    /// <summary>A secret's text: null if it is not set, otherwise <see cref="Redacted"/>.</summary>
    internal static object? Secret(string? value) => value is null ? null : Redacted;

    /// <summary>Appends the members as the compiler-generated PrintMembers would.</summary>
    internal static bool Print(StringBuilder builder, params (string Name, object? Value)[] members)
    {
        for (int i = 0; i < members.Length; i++)
        {
            if (i > 0)
            {
                builder.Append(", ");
            }
            builder.Append(members[i].Name).Append(" = ").Append(members[i].Value);
        }
        return true;
    }
}
