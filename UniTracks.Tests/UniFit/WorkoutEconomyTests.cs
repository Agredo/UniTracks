using UniTracks.Games.BaseCamp;
using UniTracks.Games.Shared.Economy;
using UniTracks.Games.Shared.Persistence;
using UniTracks.Models.Trip;
using UniTracks.Services.Game;
using UniTracks.Services.Stats;
using UniTracks.Tests.TestSupport;

namespace UniTracks.Tests.UniFit;

public class WorkoutEconomyTests
{
    private static readonly DateTimeOffset Noon = new(DateTime.Today.AddHours(12));

    [Fact]
    public void HalfAnHour_Earns35CoinsAnd5Xp()
    {
        var workouts = WorkoutEconomy.Count(new[] { Create(minutes: 30) });

        Assert.Equal(35, WorkoutEconomy.ComputeCoins(workouts));
        Assert.Equal(5, WorkoutEconomy.ComputeXp(workouts));
    }

    [Fact]
    public void MoreThanTwoHoursADay_EarnNothingExtra()
    {
        var workouts = WorkoutEconomy.Count(new[]
        {
            Create(90, Noon.AddHours(-3)),
            Create(90, Noon),
            Create(90, Noon.AddHours(3)),
            Create(90, Noon.AddDays(-1)),
        });

        Assert.Equal(new[] { 90, 90, 30 }, workouts.Select(w => w.Minutes));
    }

    [Fact]
    public void AWorkoutThatWasStartedByMistake_DoesNotCount() =>
        Assert.Empty(WorkoutEconomy.Count(new[] { Create(1), new UniFitWorkout { ID = Guid.NewGuid(), FinishedAt = Noon, Seconds = -5 } }));

    [Fact]
    public void Coins_AddUpWithTrips()
    {
        var stats = new ActivityStats
        {
            Trips = new[] { new TripActivity { DistanceKm = 5, Category = "running", Identifier = "run" } },
            Workouts = WorkoutEconomy.Count(new[] { Create(30) }),
        };

        // 500 welcome + 55 for the run + 35 for the workout.
        Assert.Equal(590, CoinEconomy.ComputeEarned(stats));
    }

    [Fact]
    public async Task Workouts_KeepTheStreakAndRaiseXp()
    {
        var repository = new InMemoryRepository();
        repository.Seed(CreateTrip(Noon.AddDays(-2)), CreateTrip(Noon));
        var gamification = new GamificationService(repository);
        Assert.Equal(1, (await gamification.ComputeAsync()).CurrentStreakDays);

        repository.Seed(Create(30, Noon.AddDays(-1)));

        var stats = await gamification.ComputeAsync();
        Assert.Equal(3, stats.CurrentStreakDays);
        Assert.Equal((2 * (5 + 2)) + 5, stats.Xp);
        Assert.Equal((1, 30, 35), (stats.WorkoutCount, stats.WorkoutMinutes, stats.WorkoutCoins));
        Assert.Equal(2, stats.TotalTrips);

        // The games read the same numbers.
        var activity = await new CoinService(repository, gamification).GetAsync();
        Assert.Equal(stats.Xp, activity.Xp);
        Assert.Equal(30, Assert.Single(activity.Workouts).Minutes);
        Assert.Equal(2, activity.TotalTrips);
    }

    [Fact]
    public void AWorkout_FeedsTheBaseCampLikeTheRunThatEarnsTheSameCoins()
    {
        var modules = Array.Empty<CampModuleLevel>();
        var run = new ActivityStats { Trips = new[] { new TripActivity { DistanceKm = 3, StartedAt = Noon, Category = "running", Identifier = "run" } } };
        var workout = new ActivityStats { Workouts = WorkoutEconomy.Count(new[] { Create(30) }) };

        Assert.Equal(
            CampEconomy.ComputeRate(run, modules, Noon.AddHours(1)),
            CampEconomy.ComputeRate(workout, modules, Noon.AddHours(1)),
            precision: 6);
        Assert.True(CampEconomy.ComputeFreshness(workout, modules, Noon.AddDays(3)) < 1);
    }

    private static UniFitWorkout Create(int minutes, DateTimeOffset? finishedAt = null) =>
        new() { ID = Guid.NewGuid(), FinishedAt = finishedAt ?? Noon, Seconds = minutes * 60 };

    private static Trip CreateTrip(DateTimeOffset start) => new()
    {
        ID = Guid.NewGuid(),
        StartTime = start,
        EndTime = start.AddMinutes(30),
        Distance = 5000,
        Locations = [],
    };
}
