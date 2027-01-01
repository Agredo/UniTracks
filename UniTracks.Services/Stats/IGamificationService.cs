using System.Collections.Generic;
using System.Threading.Tasks;
using UniTracks.Games.Shared.Persistence;
using UniTracks.Models.Achievement;
using UniTracks.Models.Trip;

namespace UniTracks.Services.Stats;

/// <summary>Computes gamification state (level, XP, streaks, achievements) from the recorded trips and the workouts from UniFit.</summary>
public interface IGamificationService
{
    /// <summary>Loads qualifying trips and computes gamification state.</summary>
    Task<GamificationStats> ComputeAsync();

    /// <summary>Computes gamification state over already-loaded qualifying trips (avoids a second trip scan).</summary>
    Task<GamificationStats> ComputeAsync(IEnumerable<Trip> trips);

    /// <summary>The workouts from UniFit that count, after the daily limit.</summary>
    Task<IReadOnlyList<WorkoutActivity>> GetWorkoutsAsync();
}
