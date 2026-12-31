using AgredoApplication.MVVM.Services.Abstractions.Navigation;
using AgredoApplication.Onboarding;
using AgredoApplication.Tutorial;
using AgredoApplication.WhatsNew;
using UniTracks.Data.Repository;
using UniTracks.Models.Trip;
using UniTracks.Models.User;
using UniTracks.Services.Settings;

namespace UniTracks.ViewModels.Guidance;

/// <summary>The first start: asks the questions and sets the app up with the answers.</summary>
public interface IWelcomeService
{
    /// <summary>Does nothing for people who already saw it or already use the app.</summary>
    Task ShowIfDueAsync();

    /// <summary>Shows the tour of the app again, and all tips when their time comes.</summary>
    Task ShowTourAgainAsync();
}

public sealed class WelcomeService(
    WelcomeFlow welcome,
    IOnboardingPresenter presenter,
    IOnboardingService onboarding,
    ITutorialEngine tutorial,
    IWhatsNewService whatsNew,
    IRepository repository,
    IRecordingSettings recording,
    INavigationService navigation) : IWelcomeService
{
    public async Task ShowIfDueAsync()
    {
        if (!await onboarding.IsDueAsync(welcome.Flow))
        {
            return;
        }

        var trips = (await repository.GetAllAsync<Trip>()).Count();
        var hasProfile = (await repository.GetAllAsync<User>()).Any();
        if (trips > 0 || hasProfile)
        {
            await onboarding.MarkAsSeenAsync(welcome.Flow);

            // The tips wait for trips, and these people have some already.
            for (var trip = 0; trip < Math.Min(trips, UniTracksTutorials.TripsBeforeFilter); trip++)
            {
                tutorial.Report(GuidanceEvents.TripRecorded);
            }

            return;
        }

        var result = await presenter.ShowAsync(welcome.Flow);
        await ApplyAsync(result.Answers);

        // For new users everything is new.
        await whatsNew.MarkAsSeenAsync();
        tutorial.Report(result.IsCompleted ? GuidanceEvents.WelcomeDone : GuidanceEvents.WelcomeSkipped);
    }

    public async Task ShowTourAgainAsync()
    {
        tutorial.Reset();
        await navigation.ShellNavigationTo(TabRoutes.Trips);
        tutorial.StartTour(UniTracksTutorials.StartTour);
    }

    private async Task ApplyAsync(OnboardingAnswers answers)
    {
        var name = answers.Get(WelcomeFlow.NameStep)?.Trim();
        await repository.Add(new User { ID = Guid.NewGuid(), Name = string.IsNullOrEmpty(name) ? null : name });

        if (answers.Get(WelcomeFlow.SportStep) is { } sport
            && (await repository.GetAllAsync<TripType>()).FirstOrDefault(type => type.Identifier == sport) is { } type)
        {
            recording.LastTripTypeId = type.ID.ToString();
            recording.RecentTripTypeIds = [type.ID];
        }
    }
}
