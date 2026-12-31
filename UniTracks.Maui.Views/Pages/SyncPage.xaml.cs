using UniTracks.ViewModels.Pages;

namespace UniTracks.Maui.Views.Pages;

public partial class SyncPage : ContentPage
{
    private readonly SyncPageViewModel viewModel;

    public SyncPage(SyncPageViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = this.viewModel = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _ = viewModel.AppearingAsync();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _ = viewModel.DisappearingAsync();
    }
}
