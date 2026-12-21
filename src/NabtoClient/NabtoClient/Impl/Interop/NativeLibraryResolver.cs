using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Nabto.Edge.Client.Impl.Interop;

/// <summary>
/// Loads the SDK library for the running platform. The build copies the libraries to
/// <c>runtimes/&lt;rid&gt;/native/</c> in the app's directory: every platform's for a portable build,
/// only one for a build with a runtime identifier. Apps reference this library as a project, so
/// NuGet's selection of runtime assets doesn't apply and this does it instead.
/// </summary>
internal static class NativeLibraryResolver
{
    private const string Library = "nabto_client";

    /// <summary>The platforms which have a library, as runtime identifiers.</summary>
    internal const string SupportedPlatforms = "linux-x64, linux-arm64, linux-arm, osx-x64, osx-arm64 and win-x64";

    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "The resolver must be registered before the first call into the SDK.")]
    internal static void Register()
    {
        NativeLibrary.SetDllImportResolver(typeof(NativeLibraryResolver).Assembly, Resolve);
    }

    /// <summary>The directory under runtimes/ with the library for this process, or null if there is none.</summary>
    internal static string? RuntimeDirectory()
    {
        string? arch = RuntimeInformation.ProcessArchitecture switch
        {
            Architecture.X64 => "x64",
            Architecture.Arm64 => "arm64",
            Architecture.Arm => "arm",
            _ => null,
        };
        if (OperatingSystem.IsMacOS())
        {
            // One universal library for x64 and arm64.
            return arch is "x64" or "arm64" ? "osx" : null;
        }
        if (OperatingSystem.IsLinux() && arch != null)
        {
            return "linux-" + arch;
        }
        if (OperatingSystem.IsWindows() && arch == "x64")
        {
            return "win-x64";
        }
        return null;
    }

    internal static string FileName()
    {
        if (OperatingSystem.IsWindows())
        {
            return "nabto_client.dll";
        }
        return OperatingSystem.IsMacOS() ? "libnabto_client.dylib" : "libnabto_client.so";
    }

    private static IntPtr Resolve(string libraryName, Assembly assembly, DllImportSearchPath? searchPath)
    {
        return libraryName == Library ? Load(assembly, searchPath) : IntPtr.Zero;
    }

    /// <summary>Load the SDK library as the bindings do. Throws <see cref="DllNotFoundException"/> if there is none.</summary>
    internal static IntPtr Load(Assembly? assembly = null, DllImportSearchPath? searchPath = null)
    {
        assembly ??= typeof(NativeLibraryResolver).Assembly;
        var directory = RuntimeDirectory();
        string? path = null;
        if (directory != null)
        {
            path = Path.Combine(AppContext.BaseDirectory, "runtimes", directory, "native", FileName());
            if (NativeLibrary.TryLoad(path, out var handle))
            {
                return handle;
            }
        }
        // The app may have put the library somewhere the default search finds it, e.g. next to the app.
        if (NativeLibrary.TryLoad(Library, assembly, searchPath, out var fallback))
        {
            return fallback;
        }
        var platform = $"{RuntimeInformation.OSDescription} ({RuntimeInformation.ProcessArchitecture})";
        throw new DllNotFoundException(directory == null
            ? $"The Nabto Edge Client SDK has no library for this platform: {platform}. Supported platforms are {SupportedPlatforms}."
            : $"The Nabto Edge Client SDK library for {platform} could not be loaded from {path}, or found by the default library search.");
    }
}
