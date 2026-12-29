namespace JordiAragonZaragoza.Cinema.Reservation.Showtime.Application.Contracts.Commands
{
    using System;
    using System.Collections.Generic;
    using JordiAragonZaragoza.Cinema.Reservation.Common.Application;
    using JordiAragonZaragoza.Cinema.Reservation.Showtime.Application.Contracts.Queries;
    using JordiAragonZaragoza.SharedKernel.Application.Attributes;
    using JordiAragonZaragoza.SharedKernel.Application.Contracts.Interfaces;

    // Reserving in the name of a customer is another intent, with another audience and another permission:
    // (BoxOffice OR Manager OR Admin) AND the on-behalf permission. The reservation belongs to the customer;
    // who made it stays in the metadata of the event (the actor of the execution context).
    [Authorize(
        Roles = $"{Roles.BoxOffice},{Roles.Manager},{Roles.Admin}",
        Permissions = ShowtimePermissions.ReserveSeatsOnBehalf)]
    public sealed record class ReserveSeatsOnBehalfCommand(
        Guid ReservationId,
        Guid ShowtimeId,
        IEnumerable<Guid> SeatsIds,
        Guid CustomerId) : ICommand<ReservationOutputDto>;
}
