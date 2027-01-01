namespace UniTracks.Games.Shared.Persistence;

/// <summary>
/// A workout that was finished in UniFit. It is copied into this app's own store, so the coins it
/// earned stay when UniFit is removed or stops sharing. The id is UniFit's own, which is what
/// keeps the same workout from counting twice.
/// </summary>
public class UniFitWorkout
{
    public Guid ID { get; set; }

    public DateTimeOffset FinishedAt { get; set; }

    public int Seconds { get; set; }
}
