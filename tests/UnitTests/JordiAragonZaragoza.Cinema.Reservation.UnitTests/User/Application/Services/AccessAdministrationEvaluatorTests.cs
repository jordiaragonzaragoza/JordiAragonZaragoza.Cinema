namespace JordiAragonZaragoza.Cinema.Reservation.UnitTests.User.Application.Services
{
    using System;
    using System.Collections.Generic;
    using AwesomeAssertions;
    using JordiAragonZaragoza.Cinema.Reservation.Common.Application;
    using JordiAragonZaragoza.Cinema.Reservation.User.Application.Services;
    using JordiAragonZaragoza.SharedKernel.Application.Contracts.Interfaces;
    using Xunit;

    public sealed class AccessAdministrationEvaluatorTests
    {
        private static readonly Guid Tenant = Guid.NewGuid();
        private static readonly Guid Partition = Guid.NewGuid();
        private static readonly Guid Cinema = Guid.NewGuid();
        private static readonly Guid OtherCinema = Guid.NewGuid();

        private static readonly ScopeContext CinemaScope = new(Tenant, Partition, Cinema);
        private static readonly ScopeContext TenantScope = new(Tenant, null, null);

        [Fact]
        public void FindDenial_WhenTheTargetIsTheScopeOfTheRequest_ShouldAllow()
        {
            var denial = Evaluate(CinemaScope, CinemaScope, roles: [Roles.Admin]);

            denial.Should().BeNull();
        }

        [Fact]
        public void FindDenial_WhenACinemaAdministratorTargetsTheWholeTenant_ShouldDeny()
        {
            // The escalation: an administrator of one cinema granting themselves access over the tenant.
            var denial = Evaluate(CinemaScope, TenantScope, roles: [Roles.Admin]);

            denial.Should().Contain("outside the scope");
        }

        [Fact]
        public void FindDenial_WhenACinemaAdministratorTargetsAnotherCinema_ShouldDeny()
        {
            var denial = Evaluate(CinemaScope, new ScopeContext(Tenant, Partition, OtherCinema), roles: [Roles.Admin]);

            denial.Should().Contain("outside the scope");
        }

        [Fact]
        public void FindDenial_WhenTheTargetIsAnotherTenant_ShouldDeny()
        {
            var denial = Evaluate(TenantScope, new ScopeContext(Guid.NewGuid(), null, null), roles: [Roles.Admin]);

            denial.Should().Contain("outside the scope");
        }

        [Fact]
        public void FindDenial_WhenATenantAdministratorTargetsACinema_ShouldAllow()
        {
            var denial = Evaluate(TenantScope, CinemaScope, roles: [Roles.Admin]);

            denial.Should().BeNull();
        }

        [Fact]
        public void FindDenial_WhenThereIsNoTargetAndTheRequestIsNotOnTheWholeTenant_ShouldDeny()
        {
            // Removing a user takes away every access of the tenant.
            var denial = Evaluate(CinemaScope, null, roles: [Roles.Admin]);

            denial.Should().Contain("outside the scope");
        }

        [Fact]
        public void FindDenial_WhenThereIsNoTargetAndTheRequestIsOnTheWholeTenant_ShouldAllow()
        {
            var denial = Evaluate(TenantScope, null, roles: [Roles.Admin]);

            denial.Should().BeNull();
        }

        [Fact]
        public void FindDenial_WhenAnAdminGrantsARoleThatAdminImplies_ShouldAllow()
        {
            var denial = Evaluate(CinemaScope, CinemaScope, roles: [Roles.Admin], rolesToGrant: [Roles.Viewer, Roles.Manager]);

            denial.Should().BeNull();
        }

        [Fact]
        public void FindDenial_WhenAnAdminGrantsComplianceWithoutHoldingIt_ShouldDeny()
        {
            // Otherwise an Admin could give Compliance to themselves and skip the two-role requirement.
            var denial = Evaluate(CinemaScope, CinemaScope, roles: [Roles.Admin], rolesToGrant: [Roles.Compliance]);

            denial.Should().Contain(Roles.Compliance);
        }

        [Fact]
        public void FindDenial_WhenTheCallerHoldsComplianceAndGrantsIt_ShouldAllow()
        {
            var denial = Evaluate(CinemaScope, CinemaScope, roles: [Roles.Admin, Roles.Compliance], rolesToGrant: [Roles.Compliance]);

            denial.Should().BeNull();
        }

        [Fact]
        public void FindDenial_WhenAManagerGrantsAnAdminRole_ShouldDeny()
        {
            var denial = Evaluate(CinemaScope, CinemaScope, roles: [Roles.Manager], rolesToGrant: [Roles.Admin]);

            denial.Should().Contain(Roles.Admin);
        }

        [Fact]
        public void FindDenial_WhenThePermissionIsNotHeldByTheCaller_ShouldDeny()
        {
            var denial = Evaluate(CinemaScope, CinemaScope, roles: [Roles.Admin], permissions: ["a:x"], permissionsToGrant: ["b:x"]);

            denial.Should().Contain("b:x");
        }

        [Fact]
        public void FindDenial_WhenThePermissionIsHeldByTheCaller_ShouldAllow()
        {
            var denial = Evaluate(CinemaScope, CinemaScope, roles: [Roles.Admin], permissions: ["a:x", "b:x"], permissionsToGrant: ["b:x"]);

            denial.Should().BeNull();
        }

        private static string? Evaluate(
            ScopeContext requestScope,
            ScopeContext? targetScope,
            string[] roles,
            string[]? permissions = null,
            string[]? rolesToGrant = null,
            string[]? permissionsToGrant = null)
            => AccessAdministrationEvaluator.FindDenial(
                requestScope,
                targetScope,
                new HashSet<string>(roles),
                new HashSet<string>(permissions ?? []),
                rolesToGrant ?? [],
                permissionsToGrant ?? []);
    }
}
