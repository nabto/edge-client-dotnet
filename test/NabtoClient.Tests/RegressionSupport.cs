using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Nabto.Edge.Client.Impl;

namespace Nabto.Edge.Client.Tests;

/// <summary>
/// A regression test for a finding which is not fixed yet, so it fails today. It is skipped unless
/// NABTO_RUN_KNOWN_FAILING=1, which the manually started "Known failing regression tests" workflow
/// sets. The change which fixes the finding replaces this attribute with [Fact].
/// </summary>
public sealed class KnownFailingFactAttribute : FactAttribute
{
    public KnownFailingFactAttribute(string finding, string fixedIn)
    {
        if (Environment.GetEnvironmentVariable("NABTO_RUN_KNOWN_FAILING") != "1")
        {
            Skip = $"{finding} is not fixed yet (fixed in {fixedIn}). Set NABTO_RUN_KNOWN_FAILING=1 to run it.";
        }
    }
}

/// <summary>
/// Tests which compare <see cref="LiveNativeObjects"/> before and after some work. The counts are
/// global, so these tests must not run in parallel with other tests.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public class LiveNativeObjectsCollection
{
    public const string Name = "LiveNativeObjects";
}

/// <summary>
/// Tests which open TCP tunnels or listeners on local ports. A test which checks that a freed tunnel
/// stops listening fails if a test running in parallel gets the same port, so these run one at a time.
/// </summary>
[CollectionDefinition(Name)]
public class LocalPortsCollection
{
    public const string Name = "LocalPorts";
}

public static class LiveNativeObjectsAssert
{
    /// <summary>Frees what earlier tests left for the finalizer, so it is not freed during a measurement.</summary>
    public static void CollectGarbage()
    {
        for (int i = 0; i < 2; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
    }

    /// <summary>
    /// Waits for the number of live handles to drop to the baseline, without collecting garbage,
    /// so handles which are only freed by a finalizer count as leaked. Asynchronous cleanup, e.g. a
    /// connection's event listener stopping, gets a few seconds.
    /// </summary>
    public static async Task HandlesFreedAsync(long baseline)
    {
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(5);
        while (LiveNativeObjects.Handles > baseline && DateTime.UtcNow < deadline)
        {
            await Task.Delay(50);
        }
        Assert.True(LiveNativeObjects.Handles <= baseline,
            $"{LiveNativeObjects.Handles - baseline} native handles are still allocated after the work was disposed");
    }

    /// <summary>
    /// Waits for the number of native memory blocks to drop to the baseline, collecting garbage in
    /// between, so memory freed by finalizers or by asynchronous cleanup does not count as leaked.
    /// </summary>
    public static async Task MemoryFreedAsync(long baseline)
    {
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(5);
        while (true)
        {
            CollectGarbage();
            if (LiveNativeObjects.MemoryBlocks <= baseline || DateTime.UtcNow >= deadline)
            {
                break;
            }
            await Task.Delay(50);
        }
        Assert.True(LiveNativeObjects.MemoryBlocks <= baseline,
            $"{LiveNativeObjects.MemoryBlocks - baseline} native memory blocks are still allocated after the work was disposed");
    }
}

/// <summary>Runs a scenario of NabtoClient.Isolated in a child process.</summary>
public static class IsolatedScenario
{
    private static readonly JsonSerializerOptions s_jsonOptions = new() { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    /// <param name="respond">Called with each line the scenario writes to stdout; a non-null return
    /// value is written to the scenario's stdin.</param>
    /// <returns>The standard output of the scenario.</returns>
    public static async Task<string> RunAsync(string scenario, string[] args, ConnectionOptions? options = null,
        TimeSpan? timeout = null, Func<string, string?>? respond = null)
    {
        var host = Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet";
        var psi = new ProcessStartInfo(host)
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        psi.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "NabtoClient.Isolated.dll"));
        psi.ArgumentList.Add(scenario);
        foreach (var arg in args)
        {
            psi.ArgumentList.Add(arg);
        }
        if (options != null)
        {
            psi.Environment["NABTO_TEST_OPTIONS"] = JsonSerializer.Serialize(options, s_jsonOptions);
        }

        using var process = Process.Start(psi) ?? throw new InvalidOperationException($"Could not start {host}");
        var stdout = Task.Run(async () =>
        {
            var output = new StringBuilder();
            string? line;
            while ((line = await process.StandardOutput.ReadLineAsync()) != null)
            {
                output.AppendLine(line);
                var reply = respond?.Invoke(line);
                if (reply != null)
                {
                    await process.StandardInput.WriteLineAsync(reply);
                    await process.StandardInput.FlushAsync();
                }
            }
            return output.ToString();
        });
        var stderr = process.StandardError.ReadToEndAsync();
        var limit = timeout ?? TimeSpan.FromMinutes(2);
        using var cts = new CancellationTokenSource(limit);
        try
        {
            await process.WaitForExitAsync(cts.Token);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw new Xunit.Sdk.XunitException($"Scenario {scenario} did not finish within {limit}.\nstdout:\n{await stdout}\nstderr:\n{await stderr}");
        }

        var outcome = process.ExitCode switch
        {
            0 => "passed",
            1 => "failed",
            _ => "crashed",
        };
        Assert.True(process.ExitCode == 0,
            $"Scenario {scenario} {outcome} (exit code {process.ExitCode}).\nstdout:\n{await stdout}\nstderr:\n{await stderr}");
        return await stdout;
    }
}

/// <summary>A logger factory which hands out the given loggers and records the categories asked for.</summary>
public sealed class TestLoggerFactory : ILoggerFactory
{
    private readonly Func<string, ILogger> _create;

    public TestLoggerFactory(ILogger logger) : this(_ => logger)
    {
    }

    public TestLoggerFactory(Func<string, ILogger> create)
    {
        _create = create;
    }

    public ConcurrentQueue<string> Categories { get; } = new();

    public ILogger CreateLogger(string categoryName)
    {
        Categories.Enqueue(categoryName);
        return _create(categoryName);
    }

    public void AddProvider(ILoggerProvider provider) => throw new NotSupportedException();

    public void Dispose()
    {
    }
}
