namespace JordiAragonZaragoza.Cinema.Reservation.Showtime.Application.Contracts.Queries
{
    using System;
    using JordiAragonZaragoza.Cinema.Reservation.Common.Application;
    using JordiAragonZaragoza.Cinema.Reservation.Showtime.Application.Contracts.ReadModels;
    using JordiAragonZaragoza.SharedKernel.Application.Attributes;
    using JordiAragonZaragoza.SharedKernel.Application.Contracts.Interfaces;

    [Authorize(Roles = $"{Roles.Customer},{Roles.Admin},{Roles.Viewer}")]
    public sealed record class GetShowtimeQuery(
        Guid ShowtimeId)
        : IQuery<ShowtimeReadModel>;
}