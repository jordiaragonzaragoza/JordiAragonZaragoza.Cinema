namespace JordiAragonZaragoza.Cinema.Reservation.User.Application.Contracts.Commands
{
    using System;
    using System.Collections.Generic;
    using JordiAragonZaragoza.SharedKernel.Application.Attributes;
    using JordiAragonZaragoza.SharedKernel.Application.Contracts.Interfaces;

    // Admin AND permission.
    [Authorize(
        Roles = JordiAragonZaragoza.Cinema.Reservation.Common.Application.Roles.Admin,
        Permissions = UserPermissions.GrantUser)]
    public sealed record class GrantUserCommand(
        Guid UserId,
        Guid TenantId,
        Guid? PartitionId,
        Guid? CinemaId,
        IEnumerable<string>? Roles,
        IEnumerable<string>? Permissions) : ICommand;
}
