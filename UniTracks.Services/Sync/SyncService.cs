using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using AgredoApplication.Nearby;
using UniTracks.Data.Repository;
using UniTracks.Models.Trip;
using UniTracks.Services.Comparison;
using UniTracks.Services.Data;

namespace UniTracks.Services.Sync;

/// <inheritdoc />
public sealed class SyncService : ISyncService
{
    private const string OfferTopic = "sync.offer";
    private const string AnswerTopic = "sync.answer";
    private const string TripTopic = "sync.trip";
    private const string EndTopic = "sync.end";

    // A whole day with one point per second is about 15 MB.
    private const int MaximumBytes = 64 * 1024 * 1024;

    /// <summary>For one message.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromMinutes(1);

    // Somebody has to read the question on the other device first.
    private static readonly TimeSpan PatienceForPeople = TimeSpan.FromMinutes(3);

    private readonly INearby nearby;
    private readonly IRepository repository;
    private readonly IGpsDataStorageService recording;
    private readonly ITripFingerprintService fingerprints;
    private readonly IDeletedTrips deleted;
    private SynchronizationContext? ui;
    private bool isWanted;

    public SyncService(INearby nearby, IRepository repository, IGpsDataStorageService recording, ITripFingerprintService fingerprints, IDeletedTrips deleted)
    {
        this.nearby = nearby;
        this.repository = repository;
        this.recording = recording;
        this.fingerprints = fingerprints;
        this.deleted = deleted;
        nearby.DevicesChanged += (_, _) => DevicesChanged?.Invoke(this, EventArgs.Empty);
        nearby.Connected = AnswerAsync;
    }

    public event EventHandler? DevicesChanged;

    public event EventHandler<SyncReceived>? Received;

    public IReadOnlyList<NearbyDevice> Devices => nearby.Devices;

    public NearbyError? Problem => nearby.DiscoveryError?.Error;

    public ISyncQuestions? Questions
    {
        get;
        set
        {
            field = value;
            nearby.PairingRequested = value is null ? null : value.ConfirmNumberAsync;
        }
    }

    public Task StartAsync()
    {
        ui = SynchronizationContext.Current;
        isWanted = true;
        return nearby.StartAsync();
    }

    public Task StopAsync()
    {
        isWanted = false;
        return nearby.StopAsync();
    }

    public Task PauseAsync() => isWanted ? nearby.StopAsync() : Task.CompletedTask;

    public Task ResumeAsync() => isWanted ? nearby.StartAsync() : Task.CompletedTask;

    public Task PairAsync(NearbyDevice device) =>
        nearby.PairAsync(device, (Questions ?? throw new InvalidOperationException("Nobody can confirm the number.")).ConfirmNumberAsync);

    public Task ForgetAsync(NearbyDevice device) => nearby.ForgetAsync(device);

    public async Task<SyncResult> SyncAsync(NearbyDevice device, IProgress<SyncProgress>? progress = null, CancellationToken cancellation = default)
    {
        if (recording.IsTripInProgress)
        {
            throw new SyncException(SyncAnswer.Recording, isHere: true);
        }

        try
        {
            await using var connection = await nearby.ConnectAsync(device, cancellation);
            var here = await ListAsync();
            await SendAsync(connection, OfferTopic, here, SyncJson.Default.TripList, cancellation);
            var there = await ReadAsync(await ReceiveAsync(connection, PatienceForPeople, cancellation), AnswerTopic, SyncJson.Default.TripList, cancellation);
            if (there.Answer != SyncAnswer.Yes)
            {
                throw new SyncException(there.Answer);
            }

            Check(there);

            // One after the other: if both sent at once, both could wait for the other to read.
            var (outgoing, incoming) = (here.MissingIn(there), there.MissingIn(here));
            var done = 0;
            void Step() => progress?.Report(new SyncProgress(++done, outgoing.Count + incoming.Count));
            await SendTripsAsync(connection, outgoing, Step, cancellation);
            return new SyncResult(await ReceiveTripsAsync(connection, incoming, Step, cancellation), outgoing.Count);
        }
        catch (IOException exception)
        {
            throw Lost(exception);
        }
    }

    private async Task AnswerAsync(NearbyConnection connection, CancellationToken cancellation)
    {
        TripList here, there;
        Task<NearbyMessage?> next;
        try
        {
            there = await ReadAsync(await ReceiveAsync(connection, Patience, cancellation), OfferTopic, SyncJson.Default.TripList, cancellation);
            Check(there);
            if (recording.IsTripInProgress)
            {
                throw new SyncException(SyncAnswer.Recording);
            }

            next = await AskAsync(connection, cancellation);
            here = await ListAsync();
        }
        catch (SyncException exception)
        {
            await SendAsync(connection, AnswerTopic, new TripList { Answer = exception.Answer }, SyncJson.Default.TripList, cancellation);
            return;
        }

        await SendAsync(connection, AnswerTopic, here, SyncJson.Default.TripList, cancellation);
        var received = 0;
        var outgoing = here.MissingIn(there);
        try
        {
            await ReceiveTripsAsync(connection, there.MissingIn(here), () => received++, cancellation, next);
            await SendTripsAsync(connection, outgoing, () => { }, cancellation);
        }
        catch when (received > 0)
        {
            // The trips are here already, whatever happened to the others.
            Tell(connection, new SyncResult(received, 0));
            throw;
        }

        Tell(connection, new SyncResult(received, outgoing.Count));
    }

    private void Tell(NearbyConnection connection, SyncResult result) =>
        Post(() => Received?.Invoke(this, new SyncReceived(connection.Device.Name, result)));

    private async Task<TripList> ListAsync() => new()
    {
        Trips = [.. (await repository.GetAllAsync<Trip>()).Select(trip => trip.ID)],
        Deleted = await deleted.GetAllAsync(),
    };

    private async Task SendTripsAsync(NearbyConnection connection, IReadOnlyList<Guid> trips, Action step, CancellationToken cancellation)
    {
        foreach (var id in trips)
        {
            // Deleted in the meantime? Then there is nothing to send.
            if ((await repository.GetAsync<Trip>(trip => trip.ID == id, trip => trip.Locations)).FirstOrDefault() is { } trip)
            {
                await SendAsync(connection, TripTopic, TripPacket.From(trip), SyncJson.Default.TripPacket, cancellation);
            }

            step();
        }

        await connection.SendAsync(EndTopic, ReadOnlyMemory<byte>.Empty, cancellation);
    }

    /// <param name="expected">Anything else is ignored.</param>
    /// <param name="first">The first message, if somebody already waits for it.</param>
    private async Task<int> ReceiveTripsAsync(NearbyConnection connection, IReadOnlyList<Guid> expected, Action step, CancellationToken cancellation, Task<NearbyMessage?>? first = null)
    {
        var missing = expected.ToHashSet();
        var received = 0;
        while (true)
        {
            var message = await ReceiveAsync(connection, Patience, cancellation, first);
            first = null;
            if (message.Topic == EndTopic)
            {
                return received;
            }

            var packet = await ReadAsync(message, TripTopic, SyncJson.Default.TripPacket, cancellation);
            if (missing.Remove(packet.Id))
            {
                await StoreAsync(packet);
                received++;
                step();
            }
        }
    }

    private async Task StoreAsync(TripPacket packet)
    {
        var type = packet.TripTypeId is { } id ? await repository.GetByIdAsync<TripType>(id) : null;
        var trip = await repository.Add(packet.ToTrip(type));
        try
        {
            await fingerprints.EnsureAsync(trip);
        }
        catch (Exception exception)
        {
            // Only the comparison needs it, and the next start of the app catches up.
            Trace.TraceWarning($"Indexing a received trip: {exception}");
        }
    }

    private static void Check(TripList list)
    {
        if (list.Format != TripList.CurrentFormat)
        {
            throw new SyncException(SyncAnswer.WrongVersion);
        }
    }

    private static Task SendAsync<T>(NearbyConnection connection, string topic, T content, JsonTypeInfo<T> type, CancellationToken cancellation) =>
        connection.SendAsync(topic, JsonSerializer.SerializeToUtf8Bytes(content, type), cancellation);

    private static async Task<NearbyMessage> ReceiveAsync(NearbyConnection connection, TimeSpan patience, CancellationToken cancellation, Task<NearbyMessage?>? pending = null)
    {
        try
        {
            return await (pending ?? connection.ReceiveAsync(cancellation)).WaitAsync(patience, cancellation) ?? throw Lost();
        }
        catch (TimeoutException exception)
        {
            throw new NearbyException(NearbyError.NotReachable, "The other device does not answer.", exception);
        }
    }

    private static async Task<T> ReadAsync<T>(NearbyMessage message, string topic, JsonTypeInfo<T> type, CancellationToken cancellation)
    {
        if (message.Topic != topic || message.Length > MaximumBytes)
        {
            throw new SyncException(SyncAnswer.Unreadable);
        }

        try
        {
            return JsonSerializer.Deserialize(await message.ReadAllAsync(MaximumBytes, cancellation), type) ?? throw new SyncException(SyncAnswer.Unreadable);
        }
        catch (JsonException)
        {
            throw new SyncException(SyncAnswer.Unreadable);
        }
    }

    /// <returns>The next message of the other device, which is already being waited for.</returns>
    /// <exception cref="SyncException">The person said no, or there is nobody to ask.</exception>
    private async Task<Task<NearbyMessage?>> AskAsync(NearbyConnection connection, CancellationToken cancellation)
    {
        if (Questions is not { } questions)
        {
            throw new SyncException(SyncAnswer.Refused);
        }

        using var gone = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        var answer = RunAsync(() => questions.ConfirmSyncAsync(connection.Device.Name, gone.Token));

        // The other device waits for the answer. If something comes before, it is the end of the connection.
        var next = connection.ReceiveAsync(cancellation);
        if (await Task.WhenAny(answer, next) == next)
        {
            await gone.CancelAsync();
            await next;
            throw Lost();
        }

        if (await answer)
        {
            return next;
        }

        _ = next.ContinueWith(task => task.Exception, TaskScheduler.Default);
        throw new SyncException(SyncAnswer.Refused);
    }

    /// <summary>Asks on the UI thread. If that fails, it counts as a no.</summary>
    private Task<bool> RunAsync(Func<Task<bool>> ask)
    {
        var result = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        Post(async () =>
        {
            try
            {
                result.TrySetResult(await ask());
            }
            catch (Exception exception)
            {
                Trace.TraceWarning($"Syncing: {exception}");
                result.TrySetResult(false);
            }
        });
        return result.Task;
    }

    private static NearbyException Lost(Exception? inner = null) => new(NearbyError.ConnectionLost, "The connection to the other device broke off.", inner);

    private void Post(Action action)
    {
        if (ui is { } context)
        {
            context.Post(_ => action(), null);
        }
        else
        {
            action();
        }
    }
}
