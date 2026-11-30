namespace JordiAragonZaragoza.Cinema.Reservation.User.Application.QueryHandlers.GetUserAuthorizations
{
    using System;
    using Ardalis.Specification;
    using JordiAragonZaragoza.Cinema.Reservation.User.Application.Contracts.ReadModels;

    /// <summary>
    /// Loads ALL assignment rows of a user within a tenant, across every scope level
    /// (tenant-wide, partition, cinema). It does not filter by the requested scope:
    /// UserAuthorizationResolver applies UserAuthorizationReadModel.Matches in memory and
    /// merges (union) every row that covers the requested scope, the same additive
    /// semantics as User.GetRolesFor / User.GetPermissionsFor.
    /// </summary>
    public class GetUserAuthorizationsCandidatesCachedSpecification : Specification<UserAuthorizationReadModel>
    {
        public GetUserAuthorizationsCandidatesCachedSpecification(Guid userId, Guid tenantId)
        {
            this.Query
                .Where(u => u.UserId == userId)
                .Where(u => u.TenantId == tenantId)
                .WithCacheKey($"{nameof(GetUserAuthorizationsCandidatesCachedSpecification)}_{userId}_{tenantId}");

            // Note: Intentionally NOT using AsNoTracking() to allow modifications during event projection
        }
    }
}
