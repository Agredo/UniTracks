namespace UniTracks.Games.Shared.Persistence;

/// <summary>One UniFit workout's contribution to the coin economy, after the daily limit.</summary>
public record WorkoutActivity
{
    public DateTimeOffset FinishedAt { get; init; }

    /// <summary>Full minutes that count.</summary>
    public int Minutes { get; init; }
}
