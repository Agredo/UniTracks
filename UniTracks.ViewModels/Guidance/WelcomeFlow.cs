using AgredoApplication.Onboarding;
using UniTracks.Models.Trip;
using UniTracks.Services.ApplicationModel;
using UniTracks.Services.ApplicationModel.Permissions;
using UniTracks.ViewModels.PermissionUtils;

namespace UniTracks.ViewModels.Guidance;

/// <summary>The questions of the first start.</summary>
public sealed class WelcomeFlow
{
    public const string NameStep = "name";
    public const string SportStep = "sport";
    public const string LocationStep = "location";

    /// <summary>What most people do. All other sports are on the record page. The ids are <see cref="TripType.Identifier"/>.</summary>
    private static readonly ChoiceOption[] Sports =
    [
        new("run", "Laufen", Visual: "run.png"),
        new("trailrun", "Trailrunning", Visual: "mountain.png"),
        new("walk", "Gehen", Visual: "walk.png"),
        new("hiking", "Wandern", Visual: "hike.png"),
        new("cycling", "Radfahren", Visual: "bike.png"),
        new("mountainbiking", "Mountainbiken", Visual: "bike.png"),
    ];

    public WelcomeFlow(IPermissions permissions)
    {
        Flow = new OnboardingFlow(
            "welcome",
            new InfoStep("hello")
            {
                Visual = "👋",
                Title = "Willkommen bei UniTracks",
                Text = "Zeichne deine Strecken auf, vergleiche sie und verdiene dir dabei Münzen für kleine Spiele. Alles bleibt auf deinem Gerät.",
            },
            new TextStep(NameStep)
            {
                Title = "Wie heißt du?",
                Text = "Damit begrüßt dich die App. Der Name verlässt dein Gerät nicht.",
                Placeholder = "Dein Name",
                MaximumLength = 40,
                IsOptional = true,
            },
            new ChoiceStep(SportStep, Sports)
            {
                Title = "Was machst du am liebsten?",
                Text = "Das ist beim ersten Trip schon ausgewählt. Du kannst es jederzeit ändern und hast dann viele weitere Sportarten zur Wahl.",
                IsOptional = true,
            },
            new ActionStep(LocationStep, _ => AllowLocationAsync(permissions))
            {
                Visual = "📍",
                Title = "Darf UniTracks deinen Standort sehen?",
                Text = "Ohne Standort lässt sich keine Strecke aufzeichnen. Er wird nur während einer Aufnahme gelesen und nur hier gespeichert.",
                ActionText = "Standort erlauben",
                SucceededText = "Alles bereit für deinen ersten Trip.",
                FailedText = "Kein Problem. Beim Start einer Aufnahme fragt die App noch einmal.",
            },
            new InfoStep("ready")
            {
                Visual = "🏁",
                Title = "Fertig!",
                Text = "Zum Schluss zeigen wir dir kurz, wo du was findest.",
            });
    }

    public OnboardingFlow Flow { get; }

    private static async Task<bool> AllowLocationAsync(IPermissions permissions) =>
        await PermissionHelper.CheckAndRequestPermission(permissions, PermissionHelper.PrimaryLocationPermission(OperatingSystem.IsAndroid()))
            == PermissionStatus.Granted;
}
