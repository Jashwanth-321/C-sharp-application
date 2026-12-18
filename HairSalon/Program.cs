using System.Globalization;
using HairSalon.Models;
using HairSalon.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<SalonRepository>();

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

var api = app.MapGroup("/api");

api.MapGet("/services", (SalonRepository salon) => Results.Ok(salon.GetServices()));

api.MapGet("/stylists", (SalonRepository salon) => Results.Ok(salon.GetStylists()));

api.MapGet("/availability", (string serviceId, string stylistId, string date, SalonRepository salon) =>
{
    if (!DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
        return Results.BadRequest(new { error = "Date must be in yyyy-MM-dd format." });

    return Results.Ok(salon.GetAvailableSlots(serviceId, stylistId, parsed, DateTime.Now));
});

api.MapGet("/bookings", (SalonRepository salon) => Results.Ok(salon.GetBookings()));

api.MapPost("/bookings", (BookingRequest request, SalonRepository salon) =>
{
    var (booking, error) = salon.Create(request, DateTime.Now);

    return booking is null
        ? Results.BadRequest(new { error })
        : Results.Created($"/api/bookings/{booking.Id}", booking);
});

api.MapDelete("/bookings/{id:guid}", (Guid id, SalonRepository salon) =>
    salon.Cancel(id)
        ? Results.NoContent()
        : Results.NotFound(new { error = "Booking not found." }));

app.Run();
