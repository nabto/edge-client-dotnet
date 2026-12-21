namespace Nabto.Edge.ClientIam;

/// <summary>A user's <see href="https://docs.nabto.com/developer/guides/push/intro.html">Nabto Push FCM</see> configuration.</summary>
/// <param name="ProjectId">The FCM project id.</param>
/// <param name="Token">The FCM registration token, which identifies the client that receives the notifications.</param>
public sealed record Fcm(string ProjectId, string Token);

/// <summary>A Nabto Edge IAM user.</summary>
public sealed record IamUser
{
    /// <summary>Username of the user.</summary>
    public required string Username { get; init; }

    /// <summary>Display name of the user.</summary>
    public string? DisplayName { get; init; }

    /// <summary>Public key fingerprint of the user.</summary>
    public string? Fingerprint { get; init; }

    /// <summary>Password for the user. Only used by <see cref="IamClient.CreateUserAsync"/>; the device never returns it.</summary>
    public string? Password { get; init; }

    /// <summary>Server Connect Token for the user.</summary>
    public string? Sct { get; init; }

    /// <summary>The single role this user is assigned.</summary>
    public string? Role { get; init; }

    /// <summary>The <see cref="ClientIam.Fcm"/> configuration for the user.</summary>
    public Fcm? Fcm { get; init; }

    /// <summary>The push notification categories the user is subscribed to.</summary>
    public IReadOnlyList<string>? NotificationCategories { get; init; }

    // ToString() prints the password and the SCT as [redacted].
    private bool PrintMembers(System.Text.StringBuilder builder) =>
        Impl.RecordText.Print(builder,
            (nameof(Username), Username),
            (nameof(DisplayName), DisplayName),
            (nameof(Fingerprint), Fingerprint),
            (nameof(Password), Impl.RecordText.Secret(Password)),
            (nameof(Sct), Impl.RecordText.Secret(Sct)),
            (nameof(Role), Role),
            (nameof(Fcm), Fcm),
            (nameof(NotificationCategories), NotificationCategories));
}
