using System.Diagnostics;
using AgredoApplication.MVVM.Services.Abstractions.UI;
using AgredoApplication.Nearby;
using AgredoApplication.Tutorial;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UniTracks.Services.Sync;
using UniTracks.ViewModels.Guidance;

namespace UniTracks.ViewModels.Pages;

public sealed record SyncDeviceRow(NearbyDevice Device)
{
    public string Name => Device.Name;

    public string State => Device.IsPaired ? "Gekoppelt" : "Noch nicht gekoppelt";

    public bool IsPaired => Device.IsPaired;

    public bool IsNew => !Device.IsPaired;
}

/// <summary>Exchanges trips with another device. This one is visible to others only while the page is open.</summary>
public partial class SyncPageViewModel(ISyncService sync, IDialogService dialogs, ITutorialEngine tutorial) : ObservableObject, ISyncQuestions
{
    private const string Close = "Schließen";

    [ObservableProperty]
    private IReadOnlyList<SyncDeviceRow> devices = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasProblem))]
    private string? problem;

    public bool HasProblem => Problem is not null;

    [ObservableProperty]
    private bool isSearching;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsIdle))]
    private bool isBusy;

    public bool IsIdle => !IsBusy;

    [ObservableProperty]
    private string busyText = string.Empty;

    public async Task AppearingAsync()
    {
        tutorial.Report(GuidanceEvents.SyncOpened);
        sync.DevicesChanged -= OnDevicesChanged;
        sync.DevicesChanged += OnDevicesChanged;
        sync.Received -= OnReceived;
        sync.Received += OnReceived;
        sync.Questions = this;
        Refresh();
        try
        {
            await sync.StartAsync();
        }
        catch (Exception exception)
        {
            // A locked keychain, for example: the reason only comes from the system.
            await FailedAsync(exception.Message);
        }

        Refresh();
    }

    public async Task DisappearingAsync()
    {
        sync.DevicesChanged -= OnDevicesChanged;
        sync.Received -= OnReceived;
        if (sync.Questions != this)
        {
            // The page was opened a second time, and that one has taken over already.
            return;
        }

        sync.Questions = null;
        try
        {
            await sync.StopAsync();
        }
        catch (Exception exception)
        {
            Trace.TraceWarning($"Syncing did not stop: {exception}");
        }
    }

    public Task<bool> ConfirmNumberAsync(PairingRequest request, CancellationToken cancellation) =>
        dialogs.ConfirmAsync(
            $"Mit „{request.DeviceName}“ koppeln?",
            $"Vergleiche die Zahl auf beiden Geräten:\n\n{request.Code}\n\nBestätige nur, wenn sie gleich ist.",
            "Ist gleich",
            "Abbrechen").WaitAsync(cancellation);

    public async Task<bool> ConfirmSyncAsync(string deviceName, CancellationToken cancellation)
    {
        var isAllowed = await dialogs.ConfirmAsync(
            "Trips abgleichen?",
            $"„{deviceName}“ möchte Trips mit diesem Gerät abgleichen. Danach haben beide Geräte alle Trips.",
            "Abgleichen",
            "Ablehnen");
        if (isAllowed && cancellation.IsCancellationRequested)
        {
            await FailedAsync("Das andere Gerät wartet nicht mehr. Starte den Abgleich dort noch einmal.");
        }

        return isAllowed;
    }

    [RelayCommand]
    private Task PairAsync(SyncDeviceRow row) =>
        RunAsync($"Koppeln mit „{row.Name}“ …", () => sync.PairAsync(row.Device));

    [RelayCommand]
    private Task ForgetAsync(SyncDeviceRow row) => RunAsync("Einen Moment …", () => sync.ForgetAsync(row.Device));

    [RelayCommand]
    private Task SyncAsync(SyncDeviceRow row) => RunAsync($"Bestätige den Abgleich auf „{row.Name}“ …", async () =>
    {
        var progress = new Progress<SyncProgress>(step => BusyText = $"Trip {step.Done} von {step.Total} …");
        var result = await sync.SyncAsync(row.Device, progress);
        await dialogs.AlertAsync("Abgleich fertig", TextOf(result), Close);
    });

    private async Task RunAsync(string text, Func<Task> action)
    {
        if (IsBusy)
        {
            return;
        }

        BusyText = text;
        IsBusy = true;
        try
        {
            await action();
        }
        catch (NearbyException exception)
        {
            await FailedAsync(TextOf(exception.Error));
        }
        catch (SyncException exception)
        {
            await FailedAsync(TextOf(exception));
        }
        catch (Exception exception)
        {
            await FailedAsync(exception.Message);
        }
        finally
        {
            IsBusy = false;
            Refresh();
        }
    }

    private void Refresh()
    {
        Devices = [.. sync.Devices.Select(device => new SyncDeviceRow(device))];
        Problem = sync.Problem is { } error ? TextOf(error) : null;
        IsSearching = Problem is null && Devices.Count == 0;
    }

    private void OnDevicesChanged(object? sender, EventArgs e) => Refresh();

    private async void OnReceived(object? sender, SyncReceived received)
    {
        try
        {
            await dialogs.AlertAsync($"Abgleich mit „{received.DeviceName}“ fertig", TextOf(received.Result), Close);
        }
        catch (Exception exception)
        {
            Trace.TraceWarning($"Syncing: {exception}");
        }
    }

    private Task FailedAsync(string text) => dialogs.AlertAsync("Das hat nicht geklappt", text, Close);

    private static string TextOf(SyncResult result) => result switch
    {
        (0, 0) => "Beide Geräte hatten schon dieselben Trips.",
        (0, var sent) => $"{Trips(sent)} übertragen. Dieses Gerät hatte schon alle.",
        (var received, 0) => $"{Trips(received)} empfangen. Das andere Gerät hatte schon alle.",
        var (received, sent) => $"{Trips(received)} empfangen und {Trips(sent)} übertragen.",
    };

    private static string Trips(int count) => count == 1 ? "1 Trip" : $"{count} Trips";

    private static string TextOf(SyncException exception) => exception.Answer switch
    {
        SyncAnswer.Recording when exception.IsHere => "Beende zuerst die laufende Aufnahme.",
        SyncAnswer.Recording => "Auf dem anderen Gerät läuft gerade eine Aufnahme. Beende sie zuerst.",
        SyncAnswer.Refused => "Das andere Gerät hat den Abgleich abgelehnt.",
        SyncAnswer.WrongVersion => "Die beiden Geräte haben verschiedene Versionen von UniTracks. Aktualisiere die App auf beiden.",
        _ => "Das andere Gerät hat etwas geschickt, das sich nicht lesen lässt.",
    };

    private static string TextOf(NearbyError error) => error switch
    {
        NearbyError.NotPaired or NearbyError.WrongDevice => "Die Geräte kennen sich nicht mehr. Koppele sie noch einmal.",
        NearbyError.Refused => "Das andere Gerät hat abgelehnt. Dort muss diese Seite geöffnet sein.",
        NearbyError.Incompatible => "Die beiden Geräte haben verschiedene Versionen von UniTracks. Aktualisiere die App auf beiden.",
        NearbyError.PermissionDenied => "UniTracks darf nicht auf dein lokales Netzwerk zugreifen. Erlaube es in den Einstellungen des Geräts.",
        NearbyError.DiscoveryUnavailable => "Dieses Gerät kann im Netzwerk gerade nicht suchen. Ist das WLAN eingeschaltet?",
        NearbyError.ConnectionLost => "Die Verbindung ist abgebrochen. Was schon übertragen wurde, bleibt erhalten.",
        _ => "Das andere Gerät ist nicht erreichbar. Sind beide im selben WLAN, und ist dort diese Seite geöffnet?",
    };
}
