namespace JordiAragonZaragoza.Cinema.Reservation.Showtime.Application.Contracts.Commands
{
    using System;
    using JordiAragonZaragoza.SharedKernel.Application.Attributes;
    using JordiAragonZaragoza.SharedKernel.Application.Contracts.Interfaces;

    [SystemInitiated]
    public sealed record class ExpireReservedSeatsCommand(Guid ShowtimeId, Guid ReservationId) : ICommand;
}
