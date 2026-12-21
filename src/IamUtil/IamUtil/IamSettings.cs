namespace Nabto.Edge.ClientIam;

/// <summary>
/// <para>The Nabto Edge IAM configuration on a Nabto Edge device.</para>
/// <para>Note that this may be different than what is observed through a <see cref="DeviceDetails"/> instance: IamSettings represents the global configuration on the device; <see cref="DeviceDetails"/>
/// represents the IAM state for a specific connection where e.g. some pairing modes may have been disabled.</para>
/// </summary>
public sealed record IamSettings
{
    /// <summary>Is password open pairing enabled?</summary>
    public bool? PasswordOpenPairing { get; init; }

    /// <summary>Is password invite pairing enabled?</summary>
    public bool? PasswordInvitePairing { get; init; }

    /// <summary>Is local open pairing enabled?</summary>
    public bool? LocalOpenPairing { get; init; }

    /// <summary>The Server Connect Token for password open pairing.</summary>
    public string? PasswordOpenSct { get; init; }

    /// <summary>The password for password open pairing.</summary>
    public string? PasswordOpenPassword { get; init; }

    // ToString() prints the password and the SCT as [redacted].
    private bool PrintMembers(System.Text.StringBuilder builder) =>
        Impl.RecordText.Print(builder,
            (nameof(PasswordOpenPairing), PasswordOpenPairing),
            (nameof(PasswordInvitePairing), PasswordInvitePairing),
            (nameof(LocalOpenPairing), LocalOpenPairing),
            (nameof(PasswordOpenSct), Impl.RecordText.Secret(PasswordOpenSct)),
            (nameof(PasswordOpenPassword), Impl.RecordText.Secret(PasswordOpenPassword)));
}
