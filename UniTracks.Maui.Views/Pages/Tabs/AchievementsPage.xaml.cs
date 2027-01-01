using UniTracks.ViewModels.Pages.Tabs;

namespace UniTracks.Maui.Views.Pages.Tabs;

public partial class AchievementsPage : ContentPage
{
    private readonly AchievementsPageViewModel viewModel;

    public AchievementsPage(AchievementsPageViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = this.viewModel = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        // A trip or a workout may have been finished while away from the tab.
        _ = viewModel.RefreshCommand.ExecuteAsync(null);
    }
}
