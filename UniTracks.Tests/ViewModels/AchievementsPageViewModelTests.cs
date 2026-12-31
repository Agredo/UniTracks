using System.Collections.Specialized;
using UniTracks.Games.Shared.Persistence;
using UniTracks.Models.Achievement;
using UniTracks.Models.Trip;
using UniTracks.Services.Stats;
using UniTracks.Services.UniFit;
using UniTracks.ViewModels.Pages.Tabs;

namespace UniTracks.Tests.ViewModels;

public class AchievementsPageViewModelTests
{
    private readonly FakeGamification gamification = new();
    private readonly FakeImporter importer = new();
    private readonly AchievementsPageViewModel viewModel;

    public AchievementsPageViewModelTests() => viewModel = new AchievementsPageViewModel(gamification, importer);

    [Fact]
    public async Task Refresh_OnlyReplacesWhatHasChanged()
    {
        gamification.Stats = new GamificationStats { Achievements = [Create("first"), Create("ten"), Create("streak")] };
        await viewModel.RefreshCommand.ExecuteAsync(null);
        var changes = new List<NotifyCollectionChangedAction>();
        viewModel.Achievements.CollectionChanged += (_, e) => changes.Add(e.Action);

        gamification.Stats = new GamificationStats { Achievements = [Create("first"), Create("ten"), Create("streak")] };
        await viewModel.RefreshCommand.ExecuteAsync(null);
        Assert.Empty(changes);

        gamification.Stats = new GamificationStats { Achievements = [Create("first"), Create("ten"), Create("streak", progress: 1)] };
        await viewModel.RefreshCommand.ExecuteAsync(null);
        Assert.Equal([NotifyCollectionChangedAction.Replace], changes);
        Assert.Equal(gamification.Stats.Achievements, viewModel.Achievements);

        gamification.Stats = new GamificationStats { Achievements = [Create("ten")] };
        await viewModel.RefreshCommand.ExecuteAsync(null);
        Assert.Equal(gamification.Stats.Achievements, viewModel.Achievements);
    }

    [Fact]
    public async Task WorkoutsFromUniFit_ShowUpAsSoonAsTheyArrive()
    {
        await viewModel.RefreshCommand.ExecuteAsync(null);
        Assert.False(viewModel.HasWorkouts);

        gamification.Stats = new GamificationStats { WorkoutCount = 12, WorkoutMinutes = 1384, WorkoutCoins = 1444 };
        importer.Raise();

        Assert.Equal("12 Trainings · 1.384 Minuten · 1.444 🪙", viewModel.WorkoutText);
        Assert.True(viewModel.HasWorkouts);
    }

    private static Achievement Create(string id, double progress = 0) => new() { Id = id, Progress = progress, Target = 3 };

    private sealed class FakeGamification : IGamificationService
    {
        public GamificationStats Stats { get; set; } = new();

        public Task<GamificationStats> ComputeAsync() => Task.FromResult(Stats);

        public Task<GamificationStats> ComputeAsync(IEnumerable<Trip> trips) => ComputeAsync();

        public Task<IReadOnlyList<WorkoutActivity>> GetWorkoutsAsync() => Task.FromResult<IReadOnlyList<WorkoutActivity>>([]);
    }

    private sealed class FakeImporter : IUniFitWorkoutImporter
    {
        public event EventHandler? Imported;

        public Task<int> ImportAsync() => Task.FromResult(0);

        public void Raise() => Imported?.Invoke(this, EventArgs.Empty);
    }
}
