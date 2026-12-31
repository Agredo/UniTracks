namespace UniTracks.Services.Sync;

/// <summary>Remembers which trips were deleted here, so that another device does not bring them back.</summary>
public interface IDeletedTrips
{
    Task<IReadOnlyList<Guid>> GetAllAsync();

    Task AddAsync(Guid tripId);
}

/// <summary>One id per line. Not in the database, because the import replaces that one.</summary>
public sealed class DeletedTripsFile(string path) : IDeletedTrips
{
    private readonly SemaphoreSlim gate = new(1, 1);

    public async Task<IReadOnlyList<Guid>> GetAllAsync()
    {
        await gate.WaitAsync().ConfigureAwait(false);
        try
        {
            return File.Exists(path)
                ? [.. (await File.ReadAllLinesAsync(path).ConfigureAwait(false)).Select(line => Guid.TryParse(line, out var id) ? id : Guid.Empty).Where(id => id != Guid.Empty).Distinct()]
                : [];
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task AddAsync(Guid tripId)
    {
        await gate.WaitAsync().ConfigureAwait(false);
        try
        {
            await File.AppendAllLinesAsync(path, [tripId.ToString()]).ConfigureAwait(false);
        }
        finally
        {
            gate.Release();
        }
    }
}
