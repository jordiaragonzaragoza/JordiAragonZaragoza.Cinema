namespace JordiAragonZaragoza.Cinema.Reservation.Showtime.Application.Contracts.Commands
{
    using System;
    using JordiAragonZaragoza.Cinema.Reservation.Common.Application;
    using JordiAragonZaragoza.SharedKernel.Application.Attributes;
    using JordiAragonZaragoza.SharedKernel.Application.Contracts.Interfaces;

    // (Admin OR Manager) AND permission — roles are alternatives, the permission is always required.
    [Authorize(
        Roles = $"{Roles.Admin},{Roles.Manager}",
        Permissions = ShowtimePermissions.ScheduleShowtime)]
    public sealed record class ScheduleShowtimeCommand(Guid ShowtimeId, Guid AuditoriumId, Guid MovieId, DateTimeOffset SessionDateOnUtc)
        : ICommand;
}
