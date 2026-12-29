namespace JordiAragonZaragoza.Cinema.Reservation.Showtime.Application.Contracts.Commands
{
    using System;
    using System.Collections.Generic;
    using JordiAragonZaragoza.Cinema.Reservation.Showtime.Application.Contracts.Queries;
    using JordiAragonZaragoza.SharedKernel.Application.Attributes;
    using JordiAragonZaragoza.SharedKernel.Application.Contracts.Interfaces;

    // Permission only: a pure capability. The reservation belongs to the user who makes it,
    // so nobody can reserve in the name of someone else with this command <see cref="ReserveSeatsOnBehalfCommand"/>
    [Authorize(Permissions = ShowtimePermissions.ReserveSeats)]
    public sealed record class ReserveSeatsCommand(Guid ReservationId, Guid ShowtimeId, IEnumerable<Guid> SeatsIds) : ICommand<ReservationOutputDto>;
}
