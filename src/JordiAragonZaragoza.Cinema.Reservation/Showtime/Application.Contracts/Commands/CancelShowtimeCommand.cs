namespace JordiAragonZaragoza.Cinema.Reservation.Showtime.Application.Contracts.Commands
{
    using System;
    using JordiAragonZaragoza.Cinema.Reservation.Common.Application;
    using JordiAragonZaragoza.SharedKernel.Application.Attributes;
    using JordiAragonZaragoza.SharedKernel.Application.Contracts.Interfaces;

    // (Admin OR Manager) AND permission. Cancelling a showtime affects every reservation of it.
    [Authorize(
        Roles = $"{Roles.Admin},{Roles.Manager}",
        Permissions = ShowtimePermissions.Cancel)]
    public sealed record class CancelShowtimeCommand(Guid ShowtimeId) : ICommand;
}
