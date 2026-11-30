namespace JordiAragonZaragoza.Cinema.Reservation.User.Application.Contracts.Commands
{
    using System;
    using JordiAragonZaragoza.Cinema.Reservation.Common.Application;
    using JordiAragonZaragoza.SharedKernel.Application.Attributes;
    using JordiAragonZaragoza.SharedKernel.Application.Contracts.Interfaces;

    // Admin AND permission AND UserNotSelf (an Admin cannot revoke their own access and lock themselves out).
    [Authorize(
        Roles = Roles.Admin,
        Permissions = UserPermissions.RevokeUser,
        Policies = Policies.UserNotSelf)]
    public sealed record class RevokeUserCommand(
        Guid UserId,
        Guid TenantId,
        Guid? PartitionId,
        Guid? CinemaId) : ICommand, IPolicyResourceRequest
    {
        public Guid ResourceId => this.UserId;
    }
}
