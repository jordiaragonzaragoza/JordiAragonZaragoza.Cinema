namespace JordiAragonZaragoza.Cinema.Reservation.Showtime.Application.Contracts.Commands
{
    using System;
    using JordiAragonZaragoza.Cinema.Reservation.Common.Application;
    using JordiAragonZaragoza.SharedKernel.Application.Attributes;
    using JordiAragonZaragoza.SharedKernel.Application.Contracts.Interfaces;

    [Authorize(
        Roles = Roles.Admin)] // TODO: Remove this attribute when payment bounded context is implemented.
    ////[SystemInitiated]
    public sealed record class PurchaseReservationCommand(Guid ShowtimeId, Guid ReservationId) : ICommand;
}
