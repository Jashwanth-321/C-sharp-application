namespace HairSalon.Models;

public sealed record ServiceOffering(string Id, string Name, int DurationMinutes, decimal Price, string Description);

public sealed record Stylist(string Id, string Name, string Specialty);

public sealed record Booking(
    Guid Id,
    string CustomerName,
    string Phone,
    string ServiceId,
    string StylistId,
    DateOnly Date,
    TimeOnly Start,
    int DurationMinutes)
{
    public TimeOnly End => Start.AddMinutes(DurationMinutes);
}

public sealed record BookingRequest(
    string CustomerName,
    string Phone,
    string ServiceId,
    string StylistId,
    string Date,
    string Time);

/// <summary>Booking with service and stylist names resolved, ready for the UI.</summary>
public sealed record BookingView(
    Guid Id,
    string CustomerName,
    string Phone,
    string ServiceName,
    string StylistName,
    string Date,
    string Time,
    int DurationMinutes,
    decimal Price);
