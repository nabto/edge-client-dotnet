namespace Nabto.Edge.ClientIam.Tests;

using Xunit;

public class IamSettingsTest : LocalAllowAllIamFixture
{

    [Fact]
    public async Task GetIamSettings()
    {
        var iamSettings = await Iam.GetIamSettingsAsync();

        Assert.NotNull(iamSettings.LocalOpenPairing);
        Assert.NotNull(iamSettings.PasswordInvitePairing);
        Assert.NotNull(iamSettings.PasswordOpenPairing);
        Assert.NotNull(iamSettings.PasswordOpenSct);
        Assert.NotNull(iamSettings.PasswordOpenPassword);
    }

    [Fact]
    public async Task UpdateIamSettings()
    {

        // TODO This disables pairing modes which other tests are using.
        // await Iam.UpdateIamSettingsLocalOpenPairingAsync(false);
        // await Iam.UpdateIamSettingsPasswordInvitePairingAsync(false);
        // await Iam.UpdateIamSettingsPasswordOpenPairingAsync(false);

        // var iamSettings = await Iam.GetIamSettingsAsync();
        // Assert.False(iamSettings.LocalOpenPairing);
        // Assert.False(iamSettings.PasswordOpenPairing);
        // Assert.False(iamSettings.PasswordInvitePairing);


        await Iam.UpdateIamSettingsLocalOpenPairingAsync(true);
        await Iam.UpdateIamSettingsPasswordInvitePairingAsync(true);
        await Iam.UpdateIamSettingsPasswordOpenPairingAsync(true);


        var iamSettings = await Iam.GetIamSettingsAsync();
        Assert.True(iamSettings.LocalOpenPairing);
        Assert.True(iamSettings.PasswordOpenPairing);
        Assert.True(iamSettings.PasswordInvitePairing);
    }
}
