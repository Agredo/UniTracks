using AgredoApplication.Nearby;

namespace UniTracks.Services.Sync;

/// <param name="Received">Trips that are new on this device.</param>
/// <param name="Sent">Trips that are new on the other one.</param>
public sealed record SyncResult(int Received, int Sent);

public sealed record SyncProgress(int Done, int Total);

/// <summary>Another device has just synced with this one.</summary>
public sealed record SyncReceived(string DeviceName, SyncResult Result);

/// <param name="IsHere">The reason lies on this device, not on the other one.</param>
public sealed class SyncException(SyncAnswer answer, bool isHere = false) : Exception(answer.ToString())
{
    public SyncAnswer Answer { get; } = answer;

    public bool IsHere { get; } = isHere;
}

/// <summary>Whoever answers for the person at this device. The tokens are cancelled when the other device is gone.</summary>
public interface ISyncQuestions
{
    /// <summary>Whether both devices show the same number.</summary>
    Task<bool> ConfirmNumberAsync(PairingRequest request, CancellationToken cancellation);

    /// <summary>Whether the other device may exchange trips with this one.</summary>
    Task<bool> ConfirmSyncAsync(string deviceName, CancellationToken cancellation);
}

/// <summary>
/// Exchanges trips with another device in the same network, without the internet. Afterwards both have the trips of
/// both. Nothing is deleted, and a trip that both already have stays as it is.
/// </summary>
public interface ISyncService
{
    /// <summary>Raised when the devices or the problem changed.</summary>
    event EventHandler? DevicesChanged;

    event EventHandler<SyncReceived>? Received;

    IReadOnlyList<NearbyDevice> Devices { get; }

    /// <summary>Why no devices are found, or null.</summary>
    NearbyError? Problem { get; }

    /// <summary>While it is null every request is refused.</summary>
    ISyncQuestions? Questions { get; set; }

    /// <summary>Call it on the UI thread: the questions and events come back there.</summary>
    Task StartAsync();

    Task StopAsync();

    /// <summary>The app goes to the background. Does nothing unless it was started.</summary>
    Task PauseAsync();

    Task ResumeAsync();

    /// <exception cref="NearbyException" />
    Task PairAsync(NearbyDevice device);

    Task ForgetAsync(NearbyDevice device);

    /// <summary>The person at the other device has to agree. What has arrived stays, even if the connection breaks off.</summary>
    /// <exception cref="NearbyException">The connection failed.</exception>
    /// <exception cref="SyncException">One of the devices does not take part.</exception>
    Task<SyncResult> SyncAsync(NearbyDevice device, IProgress<SyncProgress>? progress = null, CancellationToken cancellation = default);
}
