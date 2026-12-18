using System.Text.Json;
using Nabto.Edge.Client.Impl.Interop;
using Xunit;

namespace Nabto.Edge.Client.Tests;

// The SDK library is the one pinned by native_libraries/sdk.json, loaded from runtimes/<rid>/native/.
public class NativeLibraryTest
{
    private static string ManifestPath()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var path = Path.Combine(dir.FullName, "native_libraries", "sdk.json");
            if (File.Exists(path))
            {
                return path;
            }
            dir = dir.Parent;
        }
        throw new FileNotFoundException("native_libraries/sdk.json was not found above " + AppContext.BaseDirectory);
    }

    [Fact]
    public void TheLoadedSdkIsTheManifestsVersion()
    {
        using var manifest = JsonDocument.Parse(File.ReadAllText(ManifestPath()));
        var version = manifest.RootElement.GetProperty("version").GetString();
        using var client = NabtoClient.Create();
        Assert.Equal(version, client.SdkVersion);
    }

    [Fact]
    public void ThisPlatformsLibraryIsInTheRuntimesDirectory()
    {
        var directory = NativeLibraryResolver.RuntimeDirectory();
        Assert.NotNull(directory);
        var path = Path.Combine(AppContext.BaseDirectory, "runtimes", directory, "native", NativeLibraryResolver.FileName());
        Assert.True(File.Exists(path), path);
        // Nothing at the root of the output directory, so the library can only come from runtimes/.
        Assert.False(File.Exists(Path.Combine(AppContext.BaseDirectory, NativeLibraryResolver.FileName())));
    }
}
