using System.Reflection;
using Xunit;

namespace Nabto.Edge.Client.Tests;

// Records with secrets print them as [redacted], so logging or interpolating one leaks nothing.
public class RecordTextTest
{
    /// <summary>
    /// Sets every string property of the record to a value of its own and checks that ToString()
    /// prints every property, with the value of each one except the secrets.
    /// </summary>
    internal static void AssertSecretsAreRedacted<T>(T record, params string[] secrets) where T : class
    {
        var properties = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance);
        foreach (var property in properties.Where(p => p.PropertyType == typeof(string)))
        {
            property.SetValue(record, "value-of-" + property.Name);
        }
        string text = record.ToString()!;
        foreach (var property in properties)
        {
            Assert.Contains(property.Name + " = ", text);
            if (property.PropertyType != typeof(string))
            {
                continue;
            }
            if (secrets.Contains(property.Name))
            {
                Assert.DoesNotContain("value-of-" + property.Name, text);
                Assert.Contains(property.Name + " = [redacted]", text);
            }
            else
            {
                Assert.Contains(property.Name + " = value-of-" + property.Name, text);
            }
        }
    }

    [Fact]
    public void ConnectionOptionsDoNotPrintSecrets()
    {
        AssertSecretsAreRedacted(new ConnectionOptions { KeepAliveInterval = 42, Local = true },
            nameof(ConnectionOptions.PrivateKey), nameof(ConnectionOptions.ServerKey),
            nameof(ConnectionOptions.ServerJwtToken), nameof(ConnectionOptions.ServerConnectToken));
    }

    [Fact]
    public void UnsetSecretsArePrintedAsNull()
    {
        string text = new ConnectionOptions { ProductId = "pr-1" }.ToString();
        Assert.Equal("ConnectionOptions { PrivateKey = , ProductId = pr-1, DeviceId = , ServerUrl = , ServerKey = , "
            + "ServerJwtToken = , ServerConnectToken = , AppName = , AppVersion = , KeepAliveInterval = , "
            + "KeepAliveRetryInterval = , KeepAliveMaxRetries = , DtlsHelloTimeout = , Local = , Remote = , "
            + "Rendezvous = , ScanLocalConnect = , IgnoreDeviceNotAttached = , ConnectTimeout = , MdnsTimeout =  }", text);
    }
}
