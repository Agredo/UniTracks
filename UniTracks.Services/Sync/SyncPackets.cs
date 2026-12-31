using System.Text.Json;
using System.Text.Json.Serialization;
using UniTracks.Models.Trip;
using LocationModel = UniTracks.Models.Location.Location;

namespace UniTracks.Services.Sync;

/// <summary>What the asked device says to an offer.</summary>
public enum SyncAnswer
{
    Yes,

    /// <summary>The person said no, or the page is not open there.</summary>
    Refused,

    /// <summary>A trip is being recorded there. It would arrive incomplete.</summary>
    Recording,

    /// <summary>The apps are too different.</summary>
    WrongVersion,

    /// <summary>What was sent makes no sense.</summary>
    Unreadable,
}

/// <summary>The trips of one device. Both devices tell each other, then each sends what the other lacks.</summary>
internal sealed record TripList
{
    /// <summary>Raise it when devices with an older app could no longer understand the packets.</summary>
    public const int CurrentFormat = 1;

    public int Format { get; set; } = CurrentFormat;

    public SyncAnswer Answer { get; set; }

    public IReadOnlyList<Guid> Trips { get; set; } = [];

    /// <summary>Trips that were deleted on purpose and must not come back.</summary>
    public IReadOnlyList<Guid> Deleted { get; set; } = [];

    /// <summary>What <paramref name="other"/> lacks and wants.</summary>
    public IReadOnlyList<Guid> MissingIn(TripList other) => [.. Trips.Except(other.Trips).Except(other.Deleted)];
}

/// <summary>One trip with its track. The measured values travel along, so both devices show the same numbers.</summary>
internal sealed record TripPacket
{
    public Guid Id { get; set; }
    public string? Name { get; set; }
    public string? Description { get; set; }
    public DateTimeOffset StartTime { get; set; }
    public DateTimeOffset EndTime { get; set; }
    public Guid? TripTypeId { get; set; }
    public double? Distance { get; set; }
    public double? AverageSpeed { get; set; }
    public double? MaxSpeed { get; set; }
    public double? MinSpeed { get; set; }
    public double? MaxAltitude { get; set; }
    public double? MinAltitude { get; set; }
    public double? ElevationGain { get; set; }
    public double? MaxAccuracy { get; set; }
    public double? MinAccuracy { get; set; }
    public double? MaxSpeedAccuracy { get; set; }
    public double? MinSpeedAccuracy { get; set; }
    public double? MaxHeading { get; set; }
    public double? MinHeading { get; set; }
    public double? MaxHeadingAccuracy { get; set; }
    public double? MinHeadingAccuracy { get; set; }
    public double? TotalTime { get; set; }
    public double? MovingTime { get; set; }
    public double? StoppedTime { get; set; }
    public IReadOnlyList<PointPacket> Points { get; set; } = [];

    public static TripPacket From(Trip trip) => new()
    {
        Id = trip.ID,
        Name = trip.Name,
        Description = trip.Description,
        StartTime = trip.StartTime,
        EndTime = trip.EndTime,
        TripTypeId = trip.TripTypeId,
        Distance = trip.Distance,
        AverageSpeed = trip.AverageSpeed,
        MaxSpeed = trip.MaxSpeed,
        MinSpeed = trip.MinSpeed,
        MaxAltitude = trip.MaxAltitude,
        MinAltitude = trip.MinAltitude,
        ElevationGain = trip.ElevationGain,
        MaxAccuracy = trip.MaxAccuracy,
        MinAccuracy = trip.MinAccuracy,
        MaxSpeedAccuracy = trip.MaxSpeedAccuracy,
        MinSpeedAccuracy = trip.MinSpeedAccuracy,
        MaxHeading = trip.MaxHeading,
        MinHeading = trip.MinHeading,
        MaxHeadingAccuracy = trip.MaxHeadingAccuracy,
        MinHeadingAccuracy = trip.MinHeadingAccuracy,
        TotalTime = trip.TotalTime,
        MovingTime = trip.MovingTime,
        StoppedTime = trip.StoppedTime,
        Points = [.. (trip.Locations ?? []).OrderBy(point => point.Timestamp).Select(PointPacket.From)],
    };

    /// <param name="type">Null when this device does not know the type.</param>
    public Trip ToTrip(TripType? type) => new()
    {
        ID = Id,
        Name = Name,
        Description = Description,
        StartTime = StartTime,
        EndTime = EndTime,
        TripTypeId = type?.ID,
        TripType = type,
        Distance = Distance,
        AverageSpeed = AverageSpeed,
        MaxSpeed = MaxSpeed,
        MinSpeed = MinSpeed,
        MaxAltitude = MaxAltitude,
        MinAltitude = MinAltitude,
        ElevationGain = ElevationGain,
        MaxAccuracy = MaxAccuracy,
        MinAccuracy = MinAccuracy,
        MaxSpeedAccuracy = MaxSpeedAccuracy,
        MinSpeedAccuracy = MinSpeedAccuracy,
        MaxHeading = MaxHeading,
        MinHeading = MinHeading,
        MaxHeadingAccuracy = MaxHeadingAccuracy,
        MinHeadingAccuracy = MinHeadingAccuracy,
        TotalTime = TotalTime,
        MovingTime = MovingTime,
        StoppedTime = StoppedTime,
        Locations = [.. Points.Select(point => point.ToLocation(Id))],
    };
}

/// <summary>A point of the track. Short names, because a long trip has thousands of them.</summary>
internal sealed record PointPacket
{
    [JsonPropertyName("t")]
    public DateTimeOffset Timestamp { get; set; }

    [JsonPropertyName("la")]
    public double Latitude { get; set; }

    [JsonPropertyName("lo")]
    public double Longitude { get; set; }

    [JsonPropertyName("al")]
    public double Altitude { get; set; }

    [JsonPropertyName("ac")]
    public double Accuracy { get; set; }

    [JsonPropertyName("s")]
    public double Speed { get; set; }

    [JsonPropertyName("sa")]
    public double SpeedAccuracy { get; set; }

    [JsonPropertyName("h")]
    public double Heading { get; set; }

    [JsonPropertyName("ha")]
    public double HeadingAccuracy { get; set; }

    public static PointPacket From(LocationModel point) => new()
    {
        Timestamp = point.Timestamp,
        Latitude = point.Latitude,
        Longitude = point.Longitude,
        Altitude = point.Altitude,
        Accuracy = point.Accuracy,
        Speed = point.Speed,
        SpeedAccuracy = point.SpeedAccuracy,
        Heading = point.Heading,
        HeadingAccuracy = point.HeadingAccuracy,
    };

    public LocationModel ToLocation(Guid tripId) => new()
    {
        ID = Guid.NewGuid(),
        TripID = tripId,
        Timestamp = Timestamp,
        Latitude = Latitude,
        Longitude = Longitude,
        Altitude = Altitude,
        Accuracy = Accuracy,
        Speed = Speed,
        SpeedAccuracy = SpeedAccuracy,
        Heading = Heading,
        HeadingAccuracy = HeadingAccuracy,
    };
}

/// <summary>Generated, because iOS cannot create serializers while the app runs.</summary>
[JsonSourceGenerationOptions(
    JsonSerializerDefaults.Web,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault,
    NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals)]
[JsonSerializable(typeof(TripList))]
[JsonSerializable(typeof(TripPacket))]
internal sealed partial class SyncJson : JsonSerializerContext;
