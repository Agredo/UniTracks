using AgredoApplication.WhatsNew;

namespace UniTracks.Maui.Services.Settings;

/// <summary>
/// Keeps the last version whose notes were shown. The key is older than the WhatsNew package: with the one of the
/// package, everybody would count as new after the update to 0.6.
/// </summary>
public sealed class PreferencesWhatsNewVersion : IWhatsNewStore
{
    private const string Key = "UniTracks.Changelog.LastSeenVersion";

    public Task<string?> LoadAsync() => Task.FromResult(Preferences.Default.Get<string?>(Key, null));

    public Task SaveAsync(string version)
    {
        Preferences.Default.Set(Key, version);
        return Task.CompletedTask;
    }
}
