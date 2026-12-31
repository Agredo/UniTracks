using CommunityToolkit.Mvvm.ComponentModel;
using UniTracks.Models.Achievement;

namespace UniTracks.ViewModels.Pages.Tabs;

/// <summary>An entry in the list of achievements that stays the same while its progress changes.</summary>
public partial class AchievementItem : ObservableObject
{
    [ObservableProperty]
    private Achievement achievement;

    public AchievementItem(Achievement achievement) => this.achievement = achievement;

    /// <summary>What a screen reader says on Windows.</summary>
    public override string ToString() => $"{Achievement.Title}, {Achievement.ProgressText}";
}
