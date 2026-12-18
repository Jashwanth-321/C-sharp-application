using System.Globalization;
using HairSalon.Models;

namespace HairSalon.Services;

/// <summary>
/// In-memory store for services, stylists and bookings. Keeps the salon rules in one place:
/// opening hours, slot length, and preventing overlapping bookings for the same stylist.
/// </summary>
public sealed class SalonRepository
{
    public const int SlotMinutes = 30;
    public static readonly TimeOnly OpeningTime = new(9, 0);
    public static readonly TimeOnly ClosingTime = new(18, 0);

    private readonly object _lock = new();

    private readonly List<ServiceOffering> _services =
    [
        new("cut", "Classic Haircut", 45, 35m, "Wash, cut and style tailored to your face shape."),
        new("beard", "Beard Trim", 20, 15m, "Precision beard shaping and neck line-up."),
        new("blowdry", "Blow Dry & Style", 30, 25m, "Smooth blow dry with finishing styling."),
        new("colour", "Hair Colour", 90, 95m, "Full colour or highlights with a gloss finish."),
        new("keratin", "Keratin Treatment", 120, 150m, "Smoothing treatment that reduces frizz for months.")
    ];

    private readonly List<Stylist> _stylists =
    [
        new("aarav", "Aarav Mehta", "Senior stylist · cuts & fades"),
        new("priya", "Priya Nair", "Colour specialist"),
        new("rahul", "Rahul Sharma", "Barber · beards & shaves"),
        new("sana", "Sana Khan", "Styling & treatments")
    ];

    private readonly List<Booking> _bookings = [];

    public IReadOnlyList<ServiceOffering> GetServices() => _services;

    public IReadOnlyList<Stylist> GetStylists() => _stylists;

    /// <summary>Returns free start times (HH:mm) for a service with a stylist on a given date.</summary>
    public IReadOnlyList<string> GetAvailableSlots(string serviceId, string stylistId, DateOnly date, DateTime now)
    {
        var service = _services.FirstOrDefault(s => s.Id == serviceId);
        if (service is null || _stylists.All(s => s.Id != stylistId)) return [];

        var today = DateOnly.FromDateTime(now);
        if (date < today) return [];

        var nowTime = TimeOnly.FromDateTime(now);
        var slots = new List<string>();

        lock (_lock)
        {
            for (var start = OpeningTime;
                 start.AddMinutes(service.DurationMinutes) <= ClosingTime;
                 start = start.AddMinutes(SlotMinutes))
            {
                if (date == today && start <= nowTime) continue;
                if (IsTaken(stylistId, date, start, service.DurationMinutes)) continue;

                slots.Add(start.ToString("HH:mm", CultureInfo.InvariantCulture));
            }
        }

        return slots;
    }

    /// <summary>Validates and stores a booking. Returns either the booking or a user-facing error.</summary>
    public (BookingView? Booking, string? Error) Create(BookingRequest request, DateTime now)
    {
        if (string.IsNullOrWhiteSpace(request.CustomerName))
            return (null, "Please enter your name.");

        var phone = request.Phone?.Trim() ?? string.Empty;
        if (phone.Count(char.IsDigit) < 7)
            return (null, "Please enter a valid phone number.");

        var service = _services.FirstOrDefault(s => s.Id == request.ServiceId);
        if (service is null) return (null, "Please choose a valid service.");

        if (_stylists.All(s => s.Id != request.StylistId))
            return (null, "Please choose a valid stylist.");

        if (!DateOnly.TryParseExact(request.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            return (null, "Please choose a valid date.");

        if (!TimeOnly.TryParseExact(request.Time, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
            return (null, "Please choose a valid time.");

        lock (_lock)
        {
            var slot = time.ToString("HH:mm", CultureInfo.InvariantCulture);
            if (!GetAvailableSlots(service.Id, request.StylistId, date, now).Contains(slot))
                return (null, "That time is no longer available. Please pick another slot.");

            var booking = new Booking(
                Guid.NewGuid(),
                request.CustomerName.Trim(),
                phone,
                service.Id,
                request.StylistId,
                date,
                time,
                service.DurationMinutes);

            _bookings.Add(booking);
            return (ToView(booking), null);
        }
    }

    public IReadOnlyList<BookingView> GetBookings()
    {
        lock (_lock)
        {
            return _bookings
                .OrderBy(b => b.Date)
                .ThenBy(b => b.Start)
                .Select(ToView)
                .ToList();
        }
    }

    public bool Cancel(Guid id)
    {
        lock (_lock)
        {
            return _bookings.RemoveAll(b => b.Id == id) > 0;
        }
    }

    // Must be called while holding _lock.
    private bool IsTaken(string stylistId, DateOnly date, TimeOnly start, int durationMinutes)
    {
        var end = start.AddMinutes(durationMinutes);
        return _bookings.Any(b =>
            b.StylistId == stylistId &&
            b.Date == date &&
            b.Start < end &&
            start < b.End);
    }

    private BookingView ToView(Booking b)
    {
        var service = _services.First(s => s.Id == b.ServiceId);
        var stylist = _stylists.First(s => s.Id == b.StylistId);

        return new BookingView(
            b.Id,
            b.CustomerName,
            b.Phone,
            service.Name,
            stylist.Name,
            b.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            b.Start.ToString("HH:mm", CultureInfo.InvariantCulture),
            b.DurationMinutes,
            service.Price);
    }
}
