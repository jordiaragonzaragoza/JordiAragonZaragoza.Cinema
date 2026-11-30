namespace JordiAragonZaragoza.Cinema.Reservation.User.Application.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using JordiAragonZaragoza.Cinema.Reservation.User.Application.Contracts.ReadModels;
    using JordiAragonZaragoza.Cinema.Reservation.User.Application.QueryHandlers.GetUserAuthorizations;
    using JordiAragonZaragoza.SharedKernel.Application.Contracts.Interfaces;
    using JordiAragonZaragoza.SharedKernel.Contracts.Repositories;

    public class UserAuthorizationResolver
    {
        private readonly ICachedSpecificationRepository<UserAuthorizationReadModel, Guid> repository;

        // Reference assignment is atomic: a reader never observes a half-written entry.
        private ResolvedAuthorization? last;

        public UserAuthorizationResolver(ICachedSpecificationRepository<UserAuthorizationReadModel, Guid> repository)
        {
            this.repository = repository ?? throw new ArgumentNullException(nameof(repository));
        }

        /// <summary>
        /// Pure resolution logic (no I/O): merges the assignments that cover the requested scope.
        /// An assignment covers a scope when its tenant is equal and each of its non-null
        /// levels (partition, cinema) is equal to the requested one; a null level means "all".
        /// A narrower assignment never applies to a broader request.
        /// </summary>
        /// <param name="candidates">The assignment rows of a user (any scope level).</param>
        /// <param name="scope">The requested scope.</param>
        /// <returns>The effective authorization, or null when no assignment covers the scope.</returns>
        public static EffectiveAuthorization? Resolve(
            IEnumerable<UserAuthorizationReadModel> candidates,
            ScopeContext scope)
        {
            ArgumentNullException.ThrowIfNull(candidates);
            ArgumentNullException.ThrowIfNull(scope);

            var matching = candidates
                .Where(candidate => candidate.Matches(scope.TenantId, scope.PartitionId, scope.DomainId))
                .ToList();

            if (matching.Count == 0)
            {
                return null;
            }

            var roles = matching
                .SelectMany(authorization => authorization.Roles)
                .Select(role => role.Value)
                .ToHashSet(StringComparer.Ordinal);

            var permissions = matching
                .SelectMany(authorization => authorization.Permissions)
                .Select(permission => permission.Value)
                .ToHashSet(StringComparer.Ordinal);

            return new EffectiveAuthorization(roles, permissions);
        }

        /// <summary>
        /// Resolves what the user can do in the requested scope, with ADDITIVE semantics:
        /// the roles and permissions of every assignment that covers the requested
        /// (tenantId, partitionId, cinemaId) are merged (union). This is the same semantics
        /// as User.GetRolesFor / User.GetPermissionsFor in the domain.
        /// </summary>
        /// <param name="userId">The ID of the user for whom to resolve authorization.</param>
        /// <param name="scope">The scope context (tenant, partition, cinema) for which to resolve authorization.</param>
        /// <param name="cancellationToken">A cancellation token that can be used to cancel the operation.</param>
        /// <returns>
        /// The effective authorization, or null when the user has no assignment covering the scope.
        /// </returns>
        public async Task<EffectiveAuthorization?> ResolveAsync(
            Guid userId,
            ScopeContext scope,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(scope);

            var cached = this.last;
            if (cached is not null && cached.UserId == userId && cached.Scope == scope)
            {
                return cached.Result;
            }

            var candidates = await this.repository.ListAsync(
                new GetUserAuthorizationsCandidatesCachedSpecification(userId, scope.TenantId), cancellationToken);

            var result = Resolve(candidates, scope);

            this.last = new ResolvedAuthorization(userId, scope, result);
            return result;
        }

        private sealed record ResolvedAuthorization(
            Guid UserId,
            ScopeContext Scope,
            EffectiveAuthorization? Result);
    }
}
