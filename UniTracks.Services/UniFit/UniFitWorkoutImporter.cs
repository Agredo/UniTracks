using AgredoApplication.AppBridge;
using UniTracks.Data.Repository;
using UniTracks.Games.Shared.Persistence;

namespace UniTracks.Services.UniFit;

/// <summary>Copies finished workouts from UniFit into this app, if the user shares them there.</summary>
public interface IUniFitWorkoutImporter
{
    /// <summary>Raised when an import has stored something new.</summary>
    event EventHandler? Imported;

    /// <summary>Safe to call at any time: workouts that are already here are skipped.</summary>
    /// <returns>How many workouts are new.</returns>
    Task<int> ImportAsync();
}

public sealed class UniFitWorkoutImporter : IUniFitWorkoutImporter
{
    /// <summary>A clock can be a little off, but a workout from next week is a mistake.</summary>
    private static readonly TimeSpan ClockTolerance = TimeSpan.FromDays(1);

    private readonly IAppBridge bridge;
    private readonly IRepository repository;
    private readonly SemaphoreSlim gate = new(1, 1);

    public UniFitWorkoutImporter(IAppBridge bridge, IRepository repository)
    {
        this.bridge = bridge;
        this.repository = repository;
    }

    public event EventHandler? Imported;

    public async Task<int> ImportAsync()
    {
        int added;
        await gate.WaitAsync();
        try
        {
            // The stores work on the calling thread, and the first import can bring years of workouts.
            added = await Task.Run(StoreNewAsync);
        }
        finally
        {
            gate.Release();
        }

        if (added > 0)
        {
            Imported?.Invoke(this, EventArgs.Empty);
        }

        return added;
    }

    private async Task<int> StoreNewAsync()
    {
        if (await bridge.ReadAsync(AppLink.Workouts, AppLink.UniFit) is not { } shared)
        {
            return 0;
        }

        var known = (await repository.GetAllAsync<UniFitWorkout>()).Select(w => w.ID).ToHashSet();
        var latest = DateTimeOffset.UtcNow + ClockTolerance;
        int added = 0;
        foreach (var workout in shared.Items)
        {
            if (workout.Id == Guid.Empty || workout.Seconds <= 0 || workout.FinishedAt > latest || !known.Add(workout.Id))
            {
                continue;
            }

            await repository.Add(new UniFitWorkout
            {
                ID = workout.Id,
                FinishedAt = workout.FinishedAt,
                Seconds = workout.Seconds,
            });
            added++;
        }

        return added;
    }
}
