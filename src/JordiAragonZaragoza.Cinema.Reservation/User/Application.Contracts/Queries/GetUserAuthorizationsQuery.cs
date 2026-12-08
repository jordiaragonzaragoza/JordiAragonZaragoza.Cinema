namespace JordiAragonZaragoza.Cinema.Reservation.User.Application.Contracts.Queries
{
    using System;
    using System.Collections.Generic;
    using JordiAragonZaragoza.Cinema.Reservation.Common.Application;
    using JordiAragonZaragoza.Cinema.Reservation.User.Application.Contracts.ReadModels;
    using JordiAragonZaragoza.SharedKernel.Application.Attributes;
    using JordiAragonZaragoza.SharedKernel.Application.Contracts.Interfaces;

    [Authorize(
            Roles = Roles.Admin,
            Permissions = UserPermissions.GetUserAuthorizations)]
    public sealed record class GetUserAuthorizationsQuery(Guid UserId, Guid TenantId, Guid? PartitionId, Guid? CinemaId) : IQuery<IReadOnlyCollection<UserAuthorizationReadModel>>;
}