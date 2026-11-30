namespace JordiAragonZaragoza.Cinema.Reservation.User.Application.Services
{
    using System.Collections.Generic;

    /// <summary>
    /// The roles and permissions a user effectively holds for a concrete scope
    /// (tenant, partition, cinema). It is the UNION of the roles and permissions of every
    /// assignment whose scope covers the requested one (additive semantics), so granting
    /// something at a narrower level never removes what was granted at a broader level.
    /// </summary>
    /// <param name="Roles">Union of the roles of all the matching assignments.</param>
    /// <param name="Permissions">Union of the permissions of all the matching assignments.</param>
    public sealed record EffectiveAuthorization(
        IReadOnlySet<string> Roles,
        IReadOnlySet<string> Permissions);
}
