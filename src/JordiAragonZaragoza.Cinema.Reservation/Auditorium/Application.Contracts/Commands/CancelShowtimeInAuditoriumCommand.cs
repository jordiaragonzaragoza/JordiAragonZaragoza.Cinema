namespace JordiAragonZaragoza.Cinema.Reservation.Auditorium.Application.Contracts.Commands
{
    using System;
    using JordiAragonZaragoza.SharedKernel.Application.Contracts.Interfaces;
    using JordiAragonZaragoza.SharedKernel.Application.Attributes;

    [SystemInitiated]
    public sealed record class CancelShowtimeInAuditoriumCommand(
        Guid AuditoriumId,
        Guid ShowtimeId) : ICommand;
}