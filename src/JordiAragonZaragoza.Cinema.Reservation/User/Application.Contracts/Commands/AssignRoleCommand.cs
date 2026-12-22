namespace JordiAragonZaragoza.Cinema.Reservation.User.Application.Contracts.Commands
{
    using System;
    using System.Collections.Generic;
    using JordiAragonZaragoza.Cinema.Reservation.Common.Application;
    using JordiAragonZaragoza.SharedKernel.Application.Attributes;
    using JordiAragonZaragoza.SharedKernel.Application.Contracts.Interfaces;

    // Admin AND permission. It also administers access: the scope and the role must stay within what the caller can delegate.
    [Authorize(
        Roles = Roles.Admin,
        Permissions = UserPermissions.AssignRole)]
    public sealed record class AssignRoleCommand(
        Guid UserId,
        Guid TenantId,
        Guid? PartitionId,
        Guid? CinemaId,
        string Role) : ICommand, IAccessAdministrationRequest
    {
        ScopeContext? IAccessAdministrationRequest.TargetScope
            => new(this.TenantId, this.PartitionId, this.CinemaId);

        IReadOnlyCollection<string> IAccessAdministrationRequest.RolesToGrant
            => [this.Role];

        IReadOnlyCollection<string> IAccessAdministrationRequest.PermissionsToGrant
            => [];
    }
}
