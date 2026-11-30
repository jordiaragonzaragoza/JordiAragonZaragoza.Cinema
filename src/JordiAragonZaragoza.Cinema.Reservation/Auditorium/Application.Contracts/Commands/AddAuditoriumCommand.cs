namespace JordiAragonZaragoza.Cinema.Reservation.Auditorium.Application.Contracts.Commands
{
    using System;
    using JordiAragonZaragoza.SharedKernel.Application.Attributes;
    using JordiAragonZaragoza.SharedKernel.Application.Contracts.Interfaces;

    [SystemInitiated]
    public sealed record class AddAuditoriumCommand(
        Guid AuditoriumId,
        Guid CinemaId,
        string Name,
        ushort Rows,
        ushort SeatsPerRow) : ICommand;
}