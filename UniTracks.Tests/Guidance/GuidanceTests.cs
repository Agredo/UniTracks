using System.Reflection;
using System.Text.RegularExpressions;
using AgredoApplication.Onboarding;
using AgredoApplication.Tutorial;
using AgredoApplication.WhatsNew;
using UniTracks.Models.Trip;
using UniTracks.Models.User;
using UniTracks.Tests.TestSupport;
using UniTracks.Tests.ViewModels.Fakes;
using UniTracks.ViewModels.Guidance;

namespace UniTracks.Tests.Guidance;

public sealed partial class GuidanceTests
{
    /// <summary>A name that exists on one side only would never show anything, and nobody would notice.</summary>
    [Fact]
    public void Every_highlighted_element_exists_on_a_page()
    {
        var plan = UniTracksTutorials.Create();
        var used = plan.Tours.SelectMany(tour => tour.Steps).Cast<Hint>().Concat(plan.Tips).Select(hint => hint.Target).OfType<string>().Distinct().Order();
        var onPages = Directory
            .EnumerateFiles(Path.Combine(RepositoryRoot(), "UniTracks.Maui.Views"), "*.xaml", SearchOption.AllDirectories)
            .SelectMany(file => TargetName().Matches(File.ReadAllText(file)).Select(match => match.Groups[1].Value))
            .Order();

        Assert.Equal(used, onPages);
    }

    [Fact]
    public void Every_tab_that_a_tour_opens_exists()
    {
        var shell = File.ReadAllText(Path.Combine(RepositoryRoot(), "UniTracks.Maui", "AppShell.xaml"));
        foreach (var route in typeof(TabRoutes).GetFields(BindingFlags.Public | BindingFlags.Static).Select(field => (string)field.GetValue(null)!))
        {
            Assert.Contains($"Route=\"{route.TrimStart('/')}\"", shell);
        }
    }

    [Fact]
    public async Task The_first_start_sets_the_app_up()
    {
        var app = new FirstStart(new() { [WelcomeFlow.NameStep] = [" Mia "], [WelcomeFlow.SportStep] = ["hiking"] });

        await app.Welcome.ShowIfDueAsync();

        Assert.Equal("Mia", Assert.Single(app.Repository.Get<User>()).Name);
        Assert.Equal(app.Hiking.ID.ToString(), app.Recording.LastTripTypeId);
        Assert.Equal([app.Hiking.ID], app.Recording.RecentTripTypeIds);
        Assert.Empty(await app.WhatsNew.GetUnseenAsync());

        // The tour starts by itself on the page that is open, and the first steps wait there.
        app.Tutorial.Look(new HashSet<string>());
        Assert.Equal(UniTracksTutorials.StartTour, app.Tutorial.Active!.Tour!.Id);
        Assert.Equal(0, app.Tutorial.GetChecklist(UniTracksTutorials.FirstSteps)!.Done);
    }

    [Fact]
    public async Task Whoever_skips_the_questions_is_left_alone()
    {
        var app = new FirstStart([], isCompleted: false);

        await app.Welcome.ShowIfDueAsync();

        Assert.Null(Assert.Single(app.Repository.Get<User>()).Name);
        Assert.Equal(string.Empty, app.Recording.LastTripTypeId);
        app.Tutorial.Look(new HashSet<string>());
        Assert.Null(app.Tutorial.Active);
        Assert.NotNull(app.Tutorial.GetChecklist(UniTracksTutorials.FirstSteps));
    }

    [Fact]
    public async Task People_who_already_use_the_app_are_not_asked()
    {
        var app = new FirstStart([]);
        app.Repository.Seed(Enumerable.Range(0, 7).Select(_ => new Trip { ID = Guid.NewGuid() }).ToArray());

        await app.Welcome.ShowIfDueAsync();
        await app.Welcome.ShowIfDueAsync();

        Assert.Equal(0, app.Presenter.Shown);
        Assert.Empty(app.Repository.Get<User>());
        Assert.NotEmpty(await app.WhatsNew.GetUnseenAsync());
        Assert.Null(app.Tutorial.GetChecklist(UniTracksTutorials.FirstSteps));

        // They have trips, so the tips for people with trips fit.
        app.Tutorial.Look(new HashSet<string> { GuidanceTargets.TripsFilter });
        Assert.Equal("filter", app.Tutorial.Active!.Hint.Id);
    }

    [Fact]
    public async Task The_tour_can_be_repeated()
    {
        var app = new FirstStart([]);
        app.Tutorial.StartTour(UniTracksTutorials.StartTour);
        app.Tutorial.Close();

        await app.Welcome.ShowTourAgainAsync();

        Assert.Equal(TabRoutes.Trips, Assert.Single(app.Navigation.Navigations).Route);
        Assert.Equal(UniTracksTutorials.StartTour, app.Tutorial.Active!.Tour!.Id);
    }

    [Fact]
    public void Every_sport_of_the_first_start_exists()
    {
        var types = File.ReadAllText(Path.Combine(RepositoryRoot(), "UniTracks.Data", "Data", "triptypes.json"));
        var sports = Assert.IsType<ChoiceStep>(new WelcomeFlow(new FakePermissions()).Flow.Steps.Single(step => step.Id == WelcomeFlow.SportStep));
        foreach (var sport in sports.OptionsFor(new OnboardingAnswers()))
        {
            Assert.Matches($"\"Identifier\":\\s*\"{sport.Id}\"", types);
            Assert.True(File.Exists(Path.Combine(RepositoryRoot(), "UniTracks.Maui", "Resources", "Images", "Icons", Path.ChangeExtension(sport.Visual!, "svg"))), sport.Visual);
        }
    }

    /// <summary>A version without notes would show nothing after the update.</summary>
    [Fact]
    public void The_newest_notes_belong_to_the_version_of_the_app()
    {
        var project = File.ReadAllText(Path.Combine(RepositoryRoot(), "UniTracks.Maui", "UniTracks.Maui.csproj"));
        Assert.Equal(DisplayVersion().Match(project).Groups[1].Value, Notes().Releases[0].Version);
    }

    private static ReleaseNotes Notes() => ReleaseNotes.FromResource(typeof(WelcomeFlow).Assembly, "whats-new.json");

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, "UniTracks.Maui.Views")))
        {
            directory = directory.Parent;
        }

        return directory!.FullName;
    }

    [GeneratedRegex("TutorialTarget\\.Name=\"([^\"]+)\"")]
    private static partial Regex TargetName();

    [GeneratedRegex("<ApplicationDisplayVersion>([^<]+)<")]
    private static partial Regex DisplayVersion();

    /// <summary>A fresh app. Only the pages are missing.</summary>
    private sealed class FirstStart
    {
        public FirstStart(Dictionary<string, List<string>> answers, bool isCompleted = true)
        {
            Repository.Seed(Hiking);
            Presenter = new FakePresenter(new OnboardingResult(isCompleted, new OnboardingAnswers(answers)));
            Welcome = new WelcomeService(
                new WelcomeFlow(new FakePermissions()),
                Presenter,
                new OnboardingService(new MemoryOnboardingStore()),
                Tutorial,
                WhatsNew,
                Repository,
                Recording,
                Navigation);
        }

        public TripType Hiking { get; } = new() { ID = Guid.NewGuid(), Name = "Wandern", Identifier = "hiking", Description = "", Category = "running" };
        public InMemoryRepository Repository { get; } = new();
        public FakePresenter Presenter { get; }
        public TutorialEngine Tutorial { get; } = Tutorials.Create();
        public WhatsNewService WhatsNew { get; } = new(Notes().Releases[0].Version, Notes, new MemoryWhatsNewStore());
        public FakeRecordingSettings Recording { get; } = new();
        public FakeNavigationService Navigation { get; } = new();
        public WelcomeService Welcome { get; }
    }

    private sealed class FakePresenter(OnboardingResult result) : IOnboardingPresenter
    {
        public int Shown { get; private set; }

        public Task<OnboardingResult> ShowAsync(OnboardingFlow flow, bool isRepeated = false)
        {
            Shown++;
            return Task.FromResult(result);
        }

        public Task<OnboardingResult?> ShowIfDueAsync(OnboardingFlow flow) => throw new NotSupportedException();
    }
}
