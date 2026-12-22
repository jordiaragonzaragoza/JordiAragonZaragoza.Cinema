namespace JordiAragonZaragoza.Cinema.Reservation.User.Application.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using JordiAragonZaragoza.Cinema.Reservation.Common.Application;
    using JordiAragonZaragoza.SharedKernel.Application.Contracts.Interfaces;

    /// <summary>
    /// The rules that keep access administration inside what the caller can administer. Pure logic, no I/O.
    /// <list type="bullet">
    /// <item><description>The target scope must be inside the scope of the request: a cinema administrator can not act
    /// on another cinema, on the partition or on the whole tenant.</description></item>
    /// <item><description>The roles granted must be ones that the caller holds or that a role of the caller implies
    /// (an Admin can delegate Manager, Customer and Viewer, but not Compliance, which keeps the two-role requirement of
    /// the irreversible operations meaningful).</description></item>
    /// <item><description>The permissions granted must be ones that the caller holds: nobody delegates a capability
    /// that they do not have.</description></item>
    /// </list>
    /// </summary>
    public static class AccessAdministrationEvaluator
    {
        private static readonly Dictionary<string, string[]> ImpliedRoles =
            new Dictionary<string, string[]>(StringComparer.Ordinal)
            {
                [Roles.Admin] = [Roles.Manager, Roles.Customer, Roles.Viewer],
            };

        /// <summary>
        /// Looks for the reason why the caller can not administer the request.
        /// </summary>
        /// <param name="requestScope">The scope the caller operates in (the scope headers of the request).</param>
        /// <param name="targetScope">The scope whose access is changed; null means the whole tenant of the request.</param>
        /// <param name="callerRoles">The effective roles of the caller in the scope of the request.</param>
        /// <param name="callerPermissions">The effective permissions of the caller in the scope of the request.</param>
        /// <param name="rolesToGrant">The roles that the request gives.</param>
        /// <param name="permissionsToGrant">The permissions that the request gives.</param>
        /// <returns>The reason, or null when the caller can administer the request.</returns>
        public static string? FindDenial(
            ScopeContext requestScope,
            ScopeContext? targetScope,
            IReadOnlySet<string> callerRoles,
            IReadOnlySet<string> callerPermissions,
            IEnumerable<string> rolesToGrant,
            IEnumerable<string> permissionsToGrant)
        {
            ArgumentNullException.ThrowIfNull(requestScope);
            ArgumentNullException.ThrowIfNull(callerRoles);
            ArgumentNullException.ThrowIfNull(callerPermissions);
            ArgumentNullException.ThrowIfNull(rolesToGrant);
            ArgumentNullException.ThrowIfNull(permissionsToGrant);

            var target = targetScope ?? new ScopeContext(requestScope.TenantId, null, null);

            if (!IsWithin(requestScope, target))
            {
                return $"the target scope ({Describe(target)}) is outside the scope of the request ({Describe(requestScope)})";
            }

            var delegableRoles = callerRoles
                .Concat(callerRoles.SelectMany(role => ImpliedRoles.TryGetValue(role, out var implied) ? implied : []))
                .ToHashSet(StringComparer.Ordinal);

            var rolesNotDelegable = rolesToGrant.Where(role => !delegableRoles.Contains(role)).ToList();
            if (rolesNotDelegable.Count > 0)
            {
                return $"the roles [{string.Join(", ", rolesNotDelegable)}] can not be delegated by the caller";
            }

            var permissionsNotHeld = permissionsToGrant.Where(permission => !callerPermissions.Contains(permission)).ToList();
            if (permissionsNotHeld.Count > 0)
            {
                return $"the permissions [{string.Join(", ", permissionsNotHeld)}] are not held by the caller";
            }

            return null;
        }

        // The target is inside the scope of the request when it is in the same tenant and, for every level that the
        // request fixes (partition, domain), it is on that same one. A request without a partition or a domain
        // operates on the whole tenant or on the whole partition.
        private static bool IsWithin(ScopeContext requestScope, ScopeContext target)
        {
            if (target.TenantId != requestScope.TenantId)
            {
                return false;
            }

            if (requestScope.PartitionId is { } partitionId && target.PartitionId != partitionId)
            {
                return false;
            }

            if (requestScope.DomainId is { } domainId && target.DomainId != domainId)
            {
                return false;
            }

            return true;
        }

        private static string Describe(ScopeContext scope)
            => $"tenant {scope.TenantId}, partition {scope.PartitionId?.ToString() ?? "-"}, domain {scope.DomainId?.ToString() ?? "-"}";
    }
}
