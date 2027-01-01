using AgredoApplication.AppBridge;
using UniTracks.Games.Shared.Persistence;
using UniTracks.Services.UniFit;
using UniTracks.Tests.TestSupport;

namespace UniTracks.Tests.UniFit;

public sealed class UniFitWorkoutImporterTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("bridge").FullName;
    private readonly InMemoryRepository repository = new();
    private readonly AppBridgeService uniFit;
    private readonly UniFitWorkoutImporter importer;

    public UniFitWorkoutImporterTests()
    {
        uniFit = Open(AppLink.UniFit);
        importer = new UniFitWorkoutImporter(Open(AppLink.UniTracks), repository);
    }

    public void Dispose() => Directory.Delete(folder, recursive: true);

    [Fact]
    public async Task WithoutUniFit_NothingHappens()
    {
        Assert.Equal(0, await importer.ImportAsync());
        Assert.Empty(await repository.GetAllAsync<UniFitWorkout>());
    }

    [Fact]
    public async Task EveryWorkout_ArrivesOnce()
    {
        var first = Create();
        await uniFit.PublishAsync(AppLink.Workouts, [first]);
        Assert.Equal(1, await importer.ImportAsync());

        await uniFit.PublishAsync(AppLink.Workouts, [Create(), first, first]);
        Assert.Equal(1, await importer.ImportAsync());
        Assert.Equal(0, await importer.ImportAsync());

        var stored = (await repository.GetAllAsync<UniFitWorkout>()).ToList();
        Assert.Equal(2, stored.Count);
        Assert.Equal((first.Id, first.FinishedAt, first.Seconds), (stored[0].ID, stored[0].FinishedAt, stored[0].Seconds));
    }

    [Fact]
    public async Task WhatWasCounted_StaysWhenUniFitStopsSharing()
    {
        await uniFit.PublishAsync(AppLink.Workouts, [Create()]);
        await importer.ImportAsync();

        await uniFit.WithdrawAsync(AppLink.Workouts);
        await importer.ImportAsync();

        Assert.Single(await repository.GetAllAsync<UniFitWorkout>());
    }

    [Fact]
    public async Task ImpossibleWorkouts_AreSkipped()
    {
        await uniFit.PublishAsync(AppLink.Workouts,
        [
            Create() with { Id = Guid.Empty },
            Create() with { Seconds = 0 },
            Create() with { FinishedAt = DateTimeOffset.UtcNow.AddDays(7) },
        ]);

        Assert.Equal(0, await importer.ImportAsync());
    }

    [Fact]
    public async Task Imported_IsOnlyRaisedForSomethingNew()
    {
        int raised = 0;
        importer.Imported += (_, _) => raised++;
        await uniFit.PublishAsync(AppLink.Workouts, [Create()]);

        await importer.ImportAsync();
        await importer.ImportAsync();

        Assert.Equal(1, raised);
    }

    /// <summary>UniFit writes exactly this. A test over there checks the same text.</summary>
    [Fact]
    public async Task TheFormat_IsTheOneUniFitWrites()
    {
        var file = Path.Combine(folder, "com.agredoapplication.unifit", "workouts.json");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        await File.WriteAllTextAsync(file, """
            {"format":1,"publishedAt":"2026-12-31T19:00:00+00:00","items":[{"id":"0b7a4f0e-5a4a-4a55-9c0e-0e6f3a1c2d3e","finishedAt":"2026-12-31T18:30:00+01:00","seconds":1800}]}
            """, TestContext.Current.CancellationToken);

        Assert.Equal(1, await importer.ImportAsync());
        var workout = Assert.Single(await repository.GetAllAsync<UniFitWorkout>());
        Assert.Equal(Guid.Parse("0b7a4f0e-5a4a-4a55-9c0e-0e6f3a1c2d3e"), workout.ID);
        Assert.Equal(new DateTimeOffset(2026, 12, 31, 18, 30, 0, TimeSpan.FromHours(1)), workout.FinishedAt);
        Assert.Equal(1800, workout.Seconds);
    }

    private static SharedWorkout Create() => new(Guid.NewGuid(), DateTimeOffset.Now.AddHours(-1), 1800);

    private AppBridgeService Open(string appId) => new(appId, new FolderBridgeStore(appId, folder));
}
