namespace JordiAragonZaragoza.Cinema.Reservation.Movie.Application.Contracts.Commands
{
    using System;
    using JordiAragonZaragoza.SharedKernel.Application.Attributes;
    using JordiAragonZaragoza.SharedKernel.Application.Contracts.Interfaces;

    [SystemInitiated]
    public sealed record class AddMovieCommand(
        Guid MovieId,
        string Title,
        TimeSpan Runtime,
        DateTimeOffset StartingPeriod,
        DateTimeOffset EndOfPeriod)
        : ICommand;
}