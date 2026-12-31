using System.Net;
using AgredoApplication.Nearby;
using AgredoApplication.Nearby.Discovery;
using UniTracks.Data.LiteDB;
using UniTracks.Data.Repository;
using UniTracks.Data.Seeding;
using UniTracks.Models.Trip;
using UniTracks.Services.Comparison;
using UniTracks.Services.Sync;
using UniTracks.Tests.TestSupport;
using UniTracks.Tests.ViewModels.Fakes;
using LocationModel = UniTracks.Models.Location.Location;

namespace UniTracks.Tests.Sync;

/// <summary>
/// A PC with SQLite and an iPhone with LiteDB, with real databases and a real encrypted connection. Only the search
/// in the network is replaced.
/// </summary>
public sealed class SyncServiceTests : IAsyncDisposable
{
    private static readonly Guid Running = new("00000000-0000-0000-0000-000000000001");

    private readonly string folder = Directory.CreateTempSubdirectory("unitracks-sync").FullName;
    private readonly FakeNetwork network = new();
    private readonly SqliteTestDatabase sqlite = new();
    private readonly LiteDatabase lite;
    private readonly Device pc;
    private readonly Device phone;

    public SyncServiceTests()
    {
        lite = new LiteDatabase(Path.Combine(folder, "phone.litedb"));
        pc = new Device("PC", sqlite.Repository, folder, network);
        phone = new Device("iPhone", new LiteDbRepository(lite), folder, network);
    }

    public async ValueTask DisposeAsync()
    {
        await pc.Nearby.DisposeAsync();
        await phone.Nearby.DisposeAsync();
        sqlite.Dispose();
        lite.Database.Dispose();
        Directory.Delete(folder, recursive: true);
    }

    [Fact]
    public async Task Afterwards_both_have_all_trips()
    {
        await PairAsync();
        var morning = await pc.RecordAsync("Morgenrunde", points: 3);
        var evening = await phone.RecordAsync("Abendrunde", points: 2);
        var received = new TaskCompletionSource<SyncReceived>();
        phone.Sync.Received += (_, result) => received.TrySetResult(result);
        var steps = new List<SyncProgress>();

        Assert.Equal(new SyncResult(1, 1), await SyncAsync(pc, new Steps(steps)));

        Assert.Equal(new SyncReceived("PC", new SyncResult(1, 1)), await received.Task.WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken));
        Assert.Equal([new SyncProgress(1, 2), new SyncProgress(2, 2)], steps);
        await phone.HasAsync(morning);
        await pc.HasAsync(evening);

        Assert.Equal(new SyncResult(0, 0), await SyncAsync(pc));
        Assert.Equal(new SyncResult(0, 0), await SyncAsync(phone));
    }

    [Fact]
    public async Task What_was_deleted_does_not_come_back_and_deletes_nothing_there()
    {
        await PairAsync();
        var trip = await pc.RecordAsync("Unwichtig", points: 2);
        await SyncAsync(phone);
        await phone.HasAsync(trip);

        await phone.Repository.Delete((await phone.TripsAsync()).Single());
        await phone.Deleted.AddAsync(trip.ID);

        Assert.Equal(new SyncResult(0, 0), await SyncAsync(phone));
        Assert.Equal(new SyncResult(0, 0), await SyncAsync(pc));
        Assert.Empty(await phone.TripsAsync());
        Assert.Equal(trip.ID, Assert.Single(await pc.TripsAsync()).ID);
    }

    [Fact]
    public async Task Nothing_is_sent_without_a_yes_there()
    {
        await PairAsync();
        await pc.RecordAsync("Privat", points: 2);
        await phone.RecordAsync("Auch privat", points: 2);
        phone.Person.Answer = false;

        Assert.Equal(SyncAnswer.Refused, (await Assert.ThrowsAsync<SyncException>(() => SyncAsync(pc))).Answer);

        Assert.Equal(["PC"], phone.Person.Asked);
        Assert.Single(await pc.TripsAsync());
        Assert.Single(await phone.TripsAsync());
    }

    [Fact]
    public async Task A_running_recording_comes_first()
    {
        await PairAsync();

        phone.Gps.IsTripInProgress = true;
        var there = await Assert.ThrowsAsync<SyncException>(() => SyncAsync(pc));
        Assert.Equal((SyncAnswer.Recording, false), (there.Answer, there.IsHere));
        Assert.Empty(phone.Person.Asked);

        var here = await Assert.ThrowsAsync<SyncException>(() => SyncAsync(phone));
        Assert.Equal((SyncAnswer.Recording, true), (here.Answer, here.IsHere));
    }

    [Fact]
    public async Task A_sport_this_device_does_not_know_is_left_out()
    {
        await PairAsync();
        var future = await pc.Repository.Add(new TripType { ID = Guid.NewGuid(), Name = "Sackhüpfen", Identifier = "sack", Description = "", Category = "fun" });
        await pc.RecordAsync("Finale", points: 2, future.ID);

        await SyncAsync(phone);

        var trip = Assert.Single(await phone.TripsAsync());
        Assert.Equal("Finale", trip.Name);
        Assert.Null(trip.TripTypeId);
    }

    private static Task<SyncResult> SyncAsync(Device from, IProgress<SyncProgress>? progress = null) =>
        from.Sync.SyncAsync(Assert.Single(from.Sync.Devices), progress, TestContext.Current.CancellationToken);

    private async Task PairAsync()
    {
        foreach (var device in new[] { pc, phone })
        {
            await new DatabaseInitializer(device.Repository).EnsureSeededAsync();
            device.Sync.Questions = device.Person;
            await device.Sync.StartAsync();
        }

        await pc.Sync.PairAsync(Assert.Single(pc.Sync.Devices));
        Assert.Equal(pc.Person.Code, phone.Person.Code);
        Assert.NotNull(pc.Person.Code);
    }

    private sealed class Device
    {
        public Device(string name, IRepository repository, string folder, FakeNetwork network)
        {
            Repository = repository;
            Deleted = new DeletedTripsFile(Path.Combine(folder, $"{name}.deleted.txt"));
            Nearby = new NearbyService(
                new NearbyOptions { ServiceType = "_unitracks._tcp", DeviceName = name },
                new FileNearbyStore(Path.Combine(folder, $"{name}.key")),
                new FakeDiscovery(network));
            Fingerprints = new TripFingerprintService(repository, new TripTypeCatalog(repository));
            Sync = new SyncService(Nearby, repository, Gps, Fingerprints, Deleted);
        }

        public IRepository Repository { get; }
        public DeletedTripsFile Deleted { get; }
        public NearbyService Nearby { get; }
        public TripFingerprintService Fingerprints { get; }
        public SyncService Sync { get; }
        public FakeGpsDataStorageService Gps { get; } = new() { IsTripInProgress = false };
        public Person Person { get; } = new();

        public async Task<IReadOnlyList<Trip>> TripsAsync() =>
            [.. await Repository.GetAllAsync<Trip>(trip => trip.Locations, trip => trip.TripType!)];

        public async Task<Trip> RecordAsync(string name, int points, Guid? type = null)
        {
            var start = new DateTimeOffset(2026, 12, 30, 7, 0, 0, TimeSpan.Zero);
            var id = Guid.NewGuid();
            return await Repository.Add(new Trip
            {
                ID = id,
                Name = name,
                Description = "Kalt, aber schön",
                StartTime = start,
                EndTime = start.AddMinutes(points),
                TripTypeId = type ?? Running,
                TripType = await Repository.GetByIdAsync<TripType>(type ?? Running),
                Distance = 1234.5,
                MovingTime = 60,
                Locations = [.. Enumerable.Range(0, points).Select(index => new LocationModel
                {
                    ID = Guid.NewGuid(),
                    TripID = id,
                    Timestamp = start.AddMinutes(index),
                    Latitude = 53.07 + (index * 0.005),
                    Longitude = 8.8,
                    Altitude = index,
                    Speed = 2.5,
                })],
            });
        }

        /// <summary>The trip has arrived with everything the pages show, and the comparison knows it.</summary>
        public async Task HasAsync(Trip expected)
        {
            var trip = Assert.Single(await TripsAsync(), trip => trip.ID == expected.ID);
            Assert.Equal(
                (expected.Name, expected.Description, expected.StartTime, expected.EndTime, expected.Distance, expected.MovingTime, expected.ElevationGain),
                (trip.Name, trip.Description, trip.StartTime, trip.EndTime, trip.Distance, trip.MovingTime, trip.ElevationGain));
            Assert.Equal("run", trip.TripType!.Identifier);
            Assert.Equal(Track(expected), Track(trip));
            Assert.NotNull(await Fingerprints.GetAsync(trip.ID));
        }

        private static IEnumerable<(DateTimeOffset, double, double, double, double)> Track(Trip trip) =>
            trip.Locations.OrderBy(point => point.Timestamp).Select(point => (point.Timestamp, point.Latitude, point.Longitude, point.Altitude, point.Speed));
    }

    private sealed class Person : ISyncQuestions
    {
        public string? Code { get; private set; }
        public bool Answer { get; set; } = true;
        public List<string> Asked { get; } = [];

        public Task<bool> ConfirmNumberAsync(PairingRequest request, CancellationToken cancellation)
        {
            Code = request.Code;
            return Task.FromResult(true);
        }

        public Task<bool> ConfirmSyncAsync(string deviceName, CancellationToken cancellation)
        {
            Asked.Add(deviceName);
            return Task.FromResult(Answer);
        }
    }

    /// <summary>Unlike <see cref="Progress{T}"/>, it reports at once.</summary>
    private sealed class Steps(List<SyncProgress> steps) : IProgress<SyncProgress>
    {
        public void Report(SyncProgress value) => steps.Add(value);
    }

    private sealed class FakeNetwork
    {
        public List<(FakeDiscovery Owner, DiscoveredService Service)> Services { get; } = [];
    }

    private sealed class FakeDiscovery(FakeNetwork network) : IServiceDiscovery
    {
        public event Action<DiscoveredService>? Found;
        public event Action<string>? Lost;
        public event Action<NearbyException>? Failed { add { } remove { } }

        public Task StartAsync(ServiceAnnouncement announcement, CancellationToken cancellation)
        {
            var service = new DiscoveredService(announcement.Name, [new IPEndPoint(IPAddress.Loopback, announcement.Port)], announcement.Text);
            foreach (var (owner, other) in network.Services)
            {
                owner.Found?.Invoke(service);
                Found?.Invoke(other);
            }

            network.Services.Add((this, service));
            return Task.CompletedTask;
        }

        public Task StopAsync()
        {
            foreach (var entry in network.Services.Where(entry => entry.Owner == this).ToList())
            {
                network.Services.Remove(entry);
                network.Services.ForEach(other => other.Owner.Lost?.Invoke(entry.Service.Name));
            }

            return Task.CompletedTask;
        }
    }
}
