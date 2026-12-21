namespace Nabto.Edge.ClientIam.Tests;

using System.Reflection;

// IAM records with passwords and SCTs print them as [redacted].
public class RecordTextTest
{
    private static void AssertSecretsAreRedacted<T>(T record, params string[] secrets) where T : class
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
    public void IamUserDoesNotPrintSecrets()
    {
        AssertSecretsAreRedacted(new IamUser { Username = "u", Fcm = new Fcm("p", "t"), NotificationCategories = new[] { "a" } },
            nameof(IamUser.Password), nameof(IamUser.Sct));
    }

    [Fact]
    public void IamSettingsDoNotPrintSecrets()
    {
        AssertSecretsAreRedacted(new IamSettings { PasswordOpenPairing = true },
            nameof(IamSettings.PasswordOpenPassword), nameof(IamSettings.PasswordOpenSct));
    }
}
