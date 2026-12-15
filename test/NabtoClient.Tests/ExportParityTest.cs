using System.Reflection;
using System.Runtime.InteropServices;
using Nabto.Edge.Client.Impl.Interop;

namespace Nabto.Edge.Client.Tests;

// Checks the bindings against the native library which is in use, so an SDK update which removes or
// renames a function, or adds an error code, fails here instead of at run time in an application.
public class ExportParityTest
{
    private static IEnumerable<(MethodInfo Method, string EntryPoint)> Imports()
    {
        return typeof(NativeMethods)
            .GetMethods(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)
            .Select(m => (Method: m, Import: m.GetCustomAttribute<LibraryImportAttribute>()))
            .Where(x => x.Import != null)
            .Select(x => (x.Method, x.Import!.EntryPoint ?? x.Method.Name));
    }

    [Fact]
    public void EveryImportIsExportedByTheLibrary()
    {
        var imports = Imports().ToList();
        Assert.NotEmpty(imports);
        var library = NativeLibrary.Load("nabto_client", typeof(NativeMethods).Assembly, null);
        var missing = imports.Where(i => !NativeLibrary.TryGetExport(library, i.EntryPoint, out _)).Select(i => i.EntryPoint).ToList();
        Assert.True(missing.Count == 0, "Not exported by the native library: " + string.Join(", ", missing));
    }

    [Fact]
    public unsafe void EveryErrorCodeOfTheLibraryIsInNabtoClientError()
    {
        // The SDK names every error code it knows; the codes are small consecutive numbers.
        var fields = typeof(NabtoClientError).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.FieldType == typeof(int))
            .ToDictionary(f => f.Name, f => (int)f.GetValue(null)!);
        var problems = new List<string>();
        int named = 0;
        for (int ec = 0; ec < 1000; ec++)
        {
            var name = Utf8.FromSdk(NativeMethods.nabto_client_error_get_string(ec));
            const string prefix = "NABTO_CLIENT_EC_";
            if (!name.StartsWith(prefix))
            {
                continue;
            }
            named++;
            var field = name.Substring(prefix.Length);
            if (!fields.TryGetValue(field, out var value))
            {
                problems.Add($"{name} ({ec}) has no NabtoClientError.{field}");
            }
            else if (value != ec)
            {
                problems.Add($"NabtoClientError.{field} is {value}, the library says {ec}");
            }
        }
        Assert.True(named > 0, "The library named no error codes");
        Assert.True(problems.Count == 0, string.Join("; ", problems));
    }
}
