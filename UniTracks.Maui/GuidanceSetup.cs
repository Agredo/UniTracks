using System.Globalization;
using AgredoApplication.Maui.Onboarding;
using AgredoApplication.Maui.Tutorial;
using AgredoApplication.Maui.WhatsNew;
using AgredoApplication.WhatsNew;
using UniTracks.Maui.Services.Settings;
using UniTracks.ViewModels.Guidance;

namespace UniTracks.Maui;

/// <summary>
/// Gives the onboarding, the tutorials and the release notes the look of UniTracks. Their content is in
/// <c>UniTracks.ViewModels.Guidance</c>.
/// </summary>
internal static class GuidanceSetup
{
    private const string Regular = "OpenSansRegular";
    private const string Semibold = "OpenSansSemibold";
    private const double EmojiSize = 88;

    // The same values as in Colors.xaml, which is not loaded yet at this point.
    private static readonly Color Surface = Color.FromArgb("#0C120E");
    private static readonly Color Card = Color.FromArgb("#182119");
    private static readonly Color CardAlt = Color.FromArgb("#1F2A22");
    private static readonly Color Stroke = Color.FromArgb("#2A382E");
    private static readonly Color Text = Color.FromArgb("#F2F7F3");
    private static readonly Color SecondaryText = Color.FromArgb("#A9B8AC");
    private static readonly Color Accent = Color.FromArgb("#4DE790");
    private static readonly Color AccentDim = Color.FromArgb("#2E7D54");
    private static readonly Color AccentSoft = Color.FromArgb("#1B3A29");
    private static readonly Color OnAccent = Color.FromArgb("#06130B");

    // The app only speaks German, whatever the language of the device is.
    private static readonly CultureInfo German = CultureInfo.GetCultureInfo("de-DE");

    public static MauiAppBuilder UseUniTracksGuidance(this MauiAppBuilder builder, string version)
    {
        builder.Services.AddSingleton<IWhatsNewStore, PreferencesWhatsNewVersion>();
        builder.Services.AddSingleton<WelcomeFlow>();
        builder.Services.AddSingleton<IWelcomeService, WelcomeService>();
        return builder
            .UseAgredoOnboarding(SetUpOnboarding)
            .UseAgredoTutorial(_ => UniTracksTutorials.Create(), SetUpTutorials)
            .UseAgredoWhatsNew(() => ReleaseNotes.FromResource(typeof(WelcomeFlow).Assembly, "whats-new.json"), options =>
            {
                options.Version = version;
                SetUpWhatsNew(options);
            });
    }

    private static void SetUpOnboarding(OnboardingOptions options)
    {
        options.Theme = new OnboardingTheme
        {
            Background = Surface,
            Surface = Card,
            SelectedSurface = AccentSoft,
            Stroke = Stroke,
            Text = Text,
            SecondaryText = SecondaryText,
            Accent = Accent,
            OnAccent = OnAccent,
            FontFamily = Regular,
            TitleFontFamily = Semibold,
            VisualHeight = 150,
        };
        options.DarkTheme = null;

        // The sports have icons, the pages an emoji like everywhere else in the app.
        options.CreateVisual = (name, _) => name.EndsWith(".png", StringComparison.Ordinal)
            ? new Image { Source = name, Aspect = Aspect.Center }
            : Emoji(name);

        options.Labels.Next = () => "Weiter";
        options.Labels.Back = () => "Zurück";
        options.Labels.Finish = () => "Los geht’s";
        options.Labels.SkipStep = () => "Überspringen";
        options.Labels.SkipAll = () => "Einführung überspringen";
        options.Labels.Chosen = () => "ausgewählt";
        options.Labels.Less = () => "Weniger";
        options.Labels.More = () => "Mehr";
        options.Labels.Position = (step, count) => $"{step} von {count}";
    }

    private static Label Emoji(string text)
    {
        var label = new Label { Text = text, FontSize = EmojiSize, HorizontalTextAlignment = TextAlignment.Center, VerticalTextAlignment = TextAlignment.Center };
        AutomationProperties.SetIsInAccessibleTree(label, false);
        return label;
    }

    private static void SetUpTutorials(TutorialOptions options)
    {
        options.Theme = new TutorialTheme
        {
            Surface = CardAlt,
            Stroke = AccentDim, // Keeps a tip apart from the cards behind it.
            Text = Text,
            SecondaryText = SecondaryText,
            Accent = Accent,
            OnAccent = OnAccent,
            FontFamily = Regular,
            TitleFontFamily = Semibold,
            CornerRadius = 18,
        };
        options.DarkTheme = null;

        options.Labels.Next = () => "Weiter";
        options.Labels.Back = () => "Zurück";
        options.Labels.Finish = () => "Fertig";
        options.Labels.Understood = () => "Verstanden";
        options.Labels.EndTour = () => "Tour beenden";
        options.Labels.HideChecklist = () => "Ausblenden";
        options.Labels.Completed = () => "erledigt";
        options.Labels.Position = (step, count) => $"{step} von {count}";
    }

    private static void SetUpWhatsNew(WhatsNewOptions options)
    {
        options.Theme = new WhatsNewTheme
        {
            Scrim = Color.FromArgb("#CC060A07"),
            Surface = Card,
            Stroke = Stroke,
            Text = Text,
            SecondaryText = SecondaryText,
            Accent = Accent,
            OnAccent = OnAccent,
            FontFamily = Regular,
            TitleFontFamily = Semibold,
        };
        options.DarkTheme = null;

        options.Labels.Title = () => "Was ist neu?";
        options.Labels.Close = () => "Alles klar";
        options.Labels.Version = release => release.Date is { } date
            ? $"Version {release.Version} · {date.ToString("d. MMMM yyyy", German)}"
            : $"Version {release.Version}";
        options.Labels.Kind = kind => kind switch
        {
            ChangeKind.Feature => "Neu",
            ChangeKind.Improvement => "Verbessert",
            _ => "Behoben",
        };
    }
}
