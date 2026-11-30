namespace JordiAragonZaragoza.Cinema.Reservation.User.Application.QueryHandlers.GetUserAuthorizations
{
    using System;
    using Ardalis.Specification;
    using JordiAragonZaragoza.Cinema.Reservation.User.Application.Contracts.Queries;
    using JordiAragonZaragoza.Cinema.Reservation.User.Application.Contracts.ReadModels;

    /// <summary>
    /// Resolves the EXACT scope-level row for a given (userId, tenantId, partitionId, cinemaId).
    /// Used by event projectors to locate the precise assignment row that a domain
    /// event refers to. Does NOT apply scope hierarchy — an event with a specific
    /// scope must only ever mutate the row matching that exact scope.
    /// A null partition or cinema in the query means "the row whose partition or cinema is null"
    /// (e.g. a tenant-level assignment), NOT "any partition or cinema".
    /// </summary>
    public sealed class GetUserAuthorizationCachedSpecification : SingleResultSpecification<UserAuthorizationReadModel>
    {
        public GetUserAuthorizationCachedSpecification(GetUserAuthorizationsQuery query)
        {
            ArgumentNullException.ThrowIfNull(query);

            var userId = query.UserId;
            var tenantId = query.TenantId;
            var partitionId = query.PartitionId;
            var cinemaId = query.CinemaId;

            // Exact match on every level. EF Core translates the comparison with a null value
            // to IS NULL, so a tenant-level event only ever targets the tenant-level row.
            this.Query
                .Where(userAuthorization => userAuthorization.UserId == userId)
                .Where(userAuthorization => userAuthorization.TenantId == tenantId)
                .Where(userAuthorization => userAuthorization.PartitionId == partitionId)
                .Where(userAuthorization => userAuthorization.DomainId == cinemaId)
                .WithCacheKey($"{typeof(GetUserAuthorizationCachedSpecification).Name}_{userId}_{tenantId}_{partitionId}_{cinemaId}");

            // Note: Intentionally NOT using AsNoTracking() to allow modifications during event projection
        }
    }
}
