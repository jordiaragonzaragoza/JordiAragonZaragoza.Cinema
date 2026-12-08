namespace JordiAragonZaragoza.Cinema.Reservation.User.Application.Contracts.Queries
{
    using System;
    using JordiAragonZaragoza.Cinema.Reservation.Common.Application;
    using JordiAragonZaragoza.Cinema.Reservation.Showtime.Application.Contracts.ReadModels;
    using JordiAragonZaragoza.SharedKernel.Application.Attributes;
    using JordiAragonZaragoza.SharedKernel.Application.Contracts.Interfaces;

    // (Customer OR Admin) AND permission AND policy (owner of the reservation, or Admin).
    // Roles OR + policy in a single attribute.
    [Authorize(
        Roles = $"{Roles.Customer},{Roles.Admin}",
        Policies = Policies.ReservationOwnerOrAdmin)]
    public sealed record class GetUserReservationQuery(Guid UserId, Guid ShowtimeId, Guid ReservationId)
        : IQuery<ReservationReadModel>, IPolicyResourceRequest
    {
        public Guid ResourceId => this.ReservationId;
    }
}