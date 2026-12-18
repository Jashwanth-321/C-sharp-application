# C-sharp-application

## Lumière Hair Salon (`HairSalon/`)

An ASP.NET Core (.NET 8) hair salon booking app. Customers pick a service, a stylist, a date and a free time slot, then confirm with their details. They can also view and cancel their appointments.

### Run

```powershell
cd HairSalon
dotnet run
```

Then open `http://localhost:5080` (or the URL printed in the console).

### Notes

- Opening hours 09:00–18:00, 30-minute slot grid. A slot is offered only if the whole service fits before closing and does not overlap another booking for the same stylist.
- Data is stored in memory and resets when the app restarts.
- API: `GET /api/services`, `GET /api/stylists`, `GET /api/availability?serviceId&stylistId&date=yyyy-MM-dd`, `GET /api/bookings`, `POST /api/bookings`, `DELETE /api/bookings/{id}`.
