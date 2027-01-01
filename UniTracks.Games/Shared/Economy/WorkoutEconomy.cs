using UniTracks.Games.Shared.Persistence;

namespace UniTracks.Games.Shared.Economy;

/// <summary>
/// What workouts from UniFit are worth. They have no distance, so their minutes count instead:
/// half an hour earns 35 coins and 5 XP, a run of 5 km earns 55 coins and 7 XP.
/// </summary>
public static class WorkoutEconomy
{
    public const int CoinsPerMinute = 1;

    public const int CoinsPerWorkout = 5;

    public const int MinutesPerXp = 10;

    public const int XpPerWorkout = 2;

    /// <summary>Same lower limit as for trips.</summary>
    public const int MinMinutes = 2;

    /// <summary>More than this on one day earns nothing extra.</summary>
    public const int MaxMinutesPerDay = 120;

    /// <summary>
    /// The workouts that count, oldest first. Whatever exceeds the daily limit is cut off, and a
    /// workout that begins beyond it does not count at all.
    /// </summary>
    public static IReadOnlyList<WorkoutActivity> Count(IEnumerable<UniFitWorkout> workouts)
    {
        var counted = new List<WorkoutActivity>();
        foreach (var day in workouts.OrderBy(w => w.FinishedAt).GroupBy(w => w.FinishedAt.LocalDateTime.Date))
        {
            int left = MaxMinutesPerDay;
            foreach (var workout in day)
            {
                int minutes = Math.Min(workout.Seconds / 60, left);
                if (minutes < MinMinutes)
                {
                    continue;
                }

                left -= minutes;
                counted.Add(new WorkoutActivity { FinishedAt = workout.FinishedAt, Minutes = minutes });
            }
        }

        return counted;
    }

    public static int ComputeCoins(IReadOnlyCollection<WorkoutActivity> workouts) =>
        workouts.Sum(w => w.Minutes) * CoinsPerMinute + workouts.Count * CoinsPerWorkout;

    public static int ComputeXp(IReadOnlyCollection<WorkoutActivity> workouts) =>
        workouts.Sum(w => w.Minutes) / MinutesPerXp + workouts.Count * XpPerWorkout;

    /// <summary>
    /// The kilometres of running that would earn the same coins, for rules that are written in
    /// kilometres such as the base camp's production.
    /// </summary>
    public static double ToWeightedKm(WorkoutActivity workout) =>
        workout.Minutes * CoinsPerMinute / (double)CoinEconomy.CoinsPerKm;
}
