using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UniTracks.Models.Achievement;
using UniTracks.Services.Stats;
using UniTracks.Services.UniFit;

namespace UniTracks.ViewModels.Pages.Tabs;

public partial class AchievementsPageViewModel : ObservableObject
{
    private static readonly CultureInfo GermanCulture = CultureInfo.GetCultureInfo("de-DE");

    private readonly IGamificationService gamificationService;

    public AchievementsPageViewModel(IGamificationService gamificationService, IUniFitWorkoutImporter uniFitWorkouts)
    {
        this.gamificationService = gamificationService;

        // The import runs while the page may already be on screen. Shell keeps the tab, so this
        // subscription lives as long as the app.
        uniFitWorkouts.Imported += async (_, _) => await LoadAsync();
    }

    [ObservableProperty]
    private int level = 1;

    [ObservableProperty]
    private int xp;

    [ObservableProperty]
    private double levelProgressFraction;

    [ObservableProperty]
    private string levelLabel = "Level 1";

    [ObservableProperty]
    private string xpLabel = "0 XP";

    [ObservableProperty]
    private int bestStreakDays;

    [ObservableProperty]
    private int currentStreakDays;

    [ObservableProperty]
    private double totalDistanceKm;

    [ObservableProperty]
    private int totalTrips;

    /// <summary>What the workouts from UniFit have earned; empty as long as there are none.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasWorkouts))]
    private string workoutText = string.Empty;

    public bool HasWorkouts => WorkoutText.Length > 0;

    public ObservableCollection<Achievement> Achievements { get; } = new();

    private async Task LoadAsync()
    {
        var stats = await gamificationService.ComputeAsync();

        Level = stats.Level;
        Xp = stats.Xp;
        LevelLabel = stats.LevelLabel;
        XpLabel = stats.XpLabel;
        LevelProgressFraction = stats.LevelProgressFraction;
        BestStreakDays = stats.BestStreakDays;
        CurrentStreakDays = stats.CurrentStreakDays;
        TotalDistanceKm = stats.TotalDistanceKm;
        TotalTrips = stats.TotalTrips;
        WorkoutText = stats.WorkoutCount == 0
            ? string.Empty
            : string.Create(GermanCulture, $"{stats.WorkoutCount:N0} {(stats.WorkoutCount == 1 ? "Training" : "Trainings")} · {stats.WorkoutMinutes:N0} Minuten · {stats.WorkoutCoins:N0} 🪙");

        ShowAchievements(stats.Achievements);
    }

    /// <summary>
    /// Only touches what has changed. Clearing the list first would throw the page out of its scroll
    /// position each time it refreshes.
    /// </summary>
    private void ShowAchievements(IReadOnlyList<Achievement> achievements)
    {
        for (int i = 0; i < achievements.Count; i++)
        {
            if (i == Achievements.Count)
            {
                Achievements.Add(achievements[i]);
            }
            else if (Achievements[i] != achievements[i])
            {
                Achievements[i] = achievements[i];
            }
        }

        while (Achievements.Count > achievements.Count)
        {
            Achievements.RemoveAt(Achievements.Count - 1);
        }
    }

    [RelayCommand]
    private async Task Refresh()
    {
        await LoadAsync();
    }
}
