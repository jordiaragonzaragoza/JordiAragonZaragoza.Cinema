namespace JordiAragonZaragoza.Cinema.Reservation.Showtime.Application.Contracts.Commands
{
    using System;
    using JordiAragonZaragoza.Cinema.Reservation.Common.Application;
    using JordiAragonZaragoza.SharedKernel.Application.Attributes;
    using JordiAragonZaragoza.SharedKernel.Application.Contracts.Interfaces;

    // (Customer OR Admin) AND permission AND policy (owner of the reservation, or Admin).
    // Roles OR + permission + policy in a single attribute.
    [Authorize(
        Roles = $"{Roles.Customer},{Roles.Admin}",
        Permissions = ShowtimePermissions.CancelReservation,
        Policies = Policies.ReservationOwnerOrAdmin)]
    public sealed record CancelReservationCommand(
        Guid ShowtimeId,
        Guid ReservationId) : ICommand, IPolicyResourceRequest
    {
        public Guid ResourceId => this.ReservationId;
    }
}
