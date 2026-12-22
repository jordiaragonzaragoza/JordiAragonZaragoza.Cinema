namespace JordiAragonZaragoza.Cinema.Reservation.User.Application.Contracts.Commands
{
    using System;
    using System.Collections.Generic;
    using JordiAragonZaragoza.Cinema.Reservation.Common.Application;
    using JordiAragonZaragoza.SharedKernel.Application.Attributes;
    using JordiAragonZaragoza.SharedKernel.Application.Contracts.Interfaces;

    // Admin AND permission AND UserNotSelf (an Admin cannot revoke their own access and lock themselves out).
    // It also administers access: the scope must stay within what the caller can administer.
    [Authorize(
        Roles = Roles.Admin,
        Permissions = UserPermissions.RevokeUser,
        Policies = Policies.UserNotSelf)]
    public sealed record class RevokeUserCommand(
        Guid UserId,
        Guid TenantId,
        Guid? PartitionId,
        Guid? CinemaId) : ICommand, IPolicyResourceRequest, IAccessAdministrationRequest
    {
        public Guid ResourceId => this.UserId;

        ScopeContext? IAccessAdministrationRequest.TargetScope
            => new(this.TenantId, this.PartitionId, this.CinemaId);

        IReadOnlyCollection<string> IAccessAdministrationRequest.RolesToGrant
            => [];

        IReadOnlyCollection<string> IAccessAdministrationRequest.PermissionsToGrant
            => [];
    }
}
