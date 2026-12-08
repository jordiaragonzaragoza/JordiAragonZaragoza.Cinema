namespace JordiAragonZaragoza.Cinema.Reservation.Showtime.Application.Contracts.Commands
{
    using System;
    using JordiAragonZaragoza.Cinema.Reservation.Common.Application;
    using JordiAragonZaragoza.SharedKernel.Application.Attributes;
    using JordiAragonZaragoza.SharedKernel.Application.Contracts.Interfaces;

    // (Admin OR Manager) AND permission. Usually dispatched by the System actor (it bypasses authorization);
    // for users it is an operational override.
    [Authorize(
        Roles = $"{Roles.Admin},{Roles.Manager}",
        Permissions = ShowtimePermissions.End)]
    [SystemInitiated]
    public sealed record class EndShowtimeCommand(Guid ShowtimeId) : ICommand;
}
