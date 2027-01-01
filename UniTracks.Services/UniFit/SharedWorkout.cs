using System.Text.Json.Serialization;
using AgredoApplication.AppBridge;

namespace UniTracks.Services.UniFit;

/// <summary>
/// What UniFit leaves for this app about a finished workout. UniFit has the same type, and the
/// names must not change on either side.
/// </summary>
public sealed record SharedWorkout(Guid Id, DateTimeOffset FinishedAt, int Seconds);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(SharedWorkout))]
internal sealed partial class SharedWorkoutJson : JsonSerializerContext;

public static class AppLink
{
    /// <summary>This app, as others find it.</summary>
    public const string UniTracks = "com.agredoapplication.unitracks";

    public const string UniFit = "com.agredoapplication.unifit";

    /// <summary>The app group on Apple devices.</summary>
    public const string AppleGroup = "group.com.agredoapplication.shared";

    public static readonly BridgeChannel<SharedWorkout> Workouts = new("workouts", SharedWorkoutJson.Default.SharedWorkout);
}
