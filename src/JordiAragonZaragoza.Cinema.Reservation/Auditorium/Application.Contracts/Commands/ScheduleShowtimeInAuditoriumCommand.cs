namespace JordiAragonZaragoza.Cinema.Reservation.Auditorium.Application.Contracts.Commands
{
    using System;
    using JordiAragonZaragoza.SharedKernel.Application.Attributes;
    using JordiAragonZaragoza.SharedKernel.Application.Contracts.Interfaces;

    [SystemInitiated]
    public sealed record class ScheduleShowtimeInAuditoriumCommand(
        Guid AuditoriumId,
        Guid ShowtimeId) : ICommand;
}