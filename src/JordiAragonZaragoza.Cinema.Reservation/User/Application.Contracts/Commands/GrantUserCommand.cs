namespace JordiAragonZaragoza.Cinema.Reservation.User.Application.Contracts.Commands
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using JordiAragonZaragoza.SharedKernel.Application.Attributes;
    using JordiAragonZaragoza.SharedKernel.Application.Contracts.Interfaces;

    // Admin AND permission. It also administers access: the scope and what it grants must stay within what the caller can delegate.
    [Authorize(
        Roles = JordiAragonZaragoza.Cinema.Reservation.Common.Application.Roles.Admin,
        Permissions = UserPermissions.GrantUser)]
    public sealed record class GrantUserCommand(
        Guid UserId,
        Guid TenantId,
        Guid? PartitionId,
        Guid? CinemaId,
        IEnumerable<string>? Roles,
        IEnumerable<string>? Permissions) : ICommand, IAccessAdministrationRequest
    {
        private readonly IReadOnlyCollection<string> rolesToGrant = Roles?.ToArray() ?? Array.Empty<string>();

        private readonly IReadOnlyCollection<string> permissionsToGrant = Permissions?.ToArray() ?? Array.Empty<string>();

        ScopeContext? IAccessAdministrationRequest.TargetScope
            => new(this.TenantId, this.PartitionId, this.CinemaId);

        IReadOnlyCollection<string> IAccessAdministrationRequest.RolesToGrant
            => this.rolesToGrant;

        IReadOnlyCollection<string> IAccessAdministrationRequest.PermissionsToGrant
            => this.permissionsToGrant;
    }
}
