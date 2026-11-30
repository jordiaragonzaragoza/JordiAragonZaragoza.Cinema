namespace JordiAragonZaragoza.Cinema.Reservation.UnitTests.User.Application.Services
{
    using System;
    using AwesomeAssertions;
    using JordiAragonZaragoza.Cinema.Reservation.User.Application.Contracts.ReadModels;
    using JordiAragonZaragoza.Cinema.Reservation.User.Application.Services;
    using JordiAragonZaragoza.SharedKernel.Application.Contracts.Interfaces;
    using Xunit;

    public sealed class UserAuthorizationResolverTests
    {
        private static readonly Guid UserId = Guid.CreateVersion7();
        private static readonly Guid TenantId = Guid.CreateVersion7();
        private static readonly Guid PartitionId = Guid.CreateVersion7();
        private static readonly Guid CinemaId = Guid.CreateVersion7();
        private static readonly Guid OtherCinemaId = Guid.CreateVersion7();

        [Fact]
        public void Resolve_WhenNoAssignmentCoversTheScope_ShouldReturnNull()
        {
            var rows = new[] { Row(PartitionId, OtherCinemaId, ["Admin"], []) };

            var result = UserAuthorizationResolver.Resolve(rows, new ScopeContext(TenantId, PartitionId, CinemaId));

            result.Should().BeNull();
        }

        [Fact]
        public void Resolve_WhenOnlyTenantLevelAssignment_ShouldApplyToAnyCinema()
        {
            var rows = new[] { Row(null, null, ["Admin"], ["cancel:showtime"]) };

            var result = UserAuthorizationResolver.Resolve(rows, new ScopeContext(TenantId, PartitionId, CinemaId));

            result.Should().NotBeNull();
            result.Roles.Should().BeEquivalentTo("Admin");
            result.Permissions.Should().BeEquivalentTo("cancel:showtime");
        }

        [Fact]
        public void Resolve_WhenNarrowerAssignmentAddsRoleOnly_ShouldKeepBroaderRolesAndPermissions()
        {
            // Regression of the former exclusive resolution: a cinema-level Viewer used to hide the tenant-level Admin.
            var rows = new[]
            {
                Row(null, null, ["Admin"], ["cancel:showtime"]),
                Row(PartitionId, CinemaId, ["Viewer"], []),
            };

            var result = UserAuthorizationResolver.Resolve(rows, new ScopeContext(TenantId, PartitionId, CinemaId));

            result!.Roles.Should().BeEquivalentTo("Admin", "Viewer");
            result.Permissions.Should().BeEquivalentTo("cancel:showtime");
        }

        [Fact]
        public void Resolve_WhenNarrowerAssignmentAddsPermission_ShouldBeAdditive()
        {
            var rows = new[]
            {
                Row(null, null, ["Admin"], []),
                Row(PartitionId, CinemaId, [], ["cancelReservation:showtime"]),
            };

            var result = UserAuthorizationResolver.Resolve(rows, new ScopeContext(TenantId, PartitionId, CinemaId));

            result!.Roles.Should().BeEquivalentTo("Admin");
            result.Permissions.Should().BeEquivalentTo("cancelReservation:showtime");
        }

        [Fact]
        public void Resolve_WhenAssignmentIsNarrowerThanTheRequest_ShouldNotApply()
        {
            var rows = new[] { Row(PartitionId, CinemaId, ["Admin"], []) };

            // Partition-level request: a cinema-level assignment must not leak upwards.
            var result = UserAuthorizationResolver.Resolve(rows, new ScopeContext(TenantId, PartitionId, null));

            result.Should().BeNull();
        }

        [Fact]
        public void Resolve_WhenCinemaAssignmentHasNoPartition_ShouldApplyToThatCinema()
        {
            // Tenant without partitions (e.g. Tenant = Cines Lys, Partition = null, Cinema = Lys Valencia).
            var rows = new[] { Row(null, CinemaId, ["Admin"], []) };

            var result = UserAuthorizationResolver.Resolve(rows, new ScopeContext(TenantId, null, CinemaId));

            result!.Roles.Should().BeEquivalentTo("Admin");
        }

        [Fact]
        public void Resolve_WhenAssignmentBelongsToAnotherTenant_ShouldNotApply()
        {
            var foreign = Row(null, null, ["Admin"], []);
            foreign.TenantId = Guid.CreateVersion7();

            var result = UserAuthorizationResolver.Resolve([foreign], new ScopeContext(TenantId, PartitionId, CinemaId));

            result.Should().BeNull();
        }

        [Fact]
        public void Resolve_WhenRowsOverlap_ShouldNotDuplicateValues()
        {
            var rows = new[]
            {
                Row(null, null, ["Admin"], ["a:x"]),
                Row(PartitionId, null, ["Admin"], ["a:x", "b:x"]),
            };

            var result = UserAuthorizationResolver.Resolve(rows, new ScopeContext(TenantId, PartitionId, CinemaId));

            result!.Roles.Should().BeEquivalentTo("Admin");
            result.Permissions.Should().BeEquivalentTo("a:x", "b:x");
        }

        private static UserAuthorizationReadModel Row(
            Guid? partitionId,
            Guid? domainId,
            string[] roles,
            string[] permissions)
        {
            var row = new UserAuthorizationReadModel(Guid.CreateVersion7())
            {
                UserId = UserId,
                TenantId = TenantId,
                PartitionId = partitionId,
                DomainId = domainId,
            };

            foreach (var role in roles)
            {
                row.Roles.Add(new RoleReadModel(Guid.CreateVersion7(), role));
            }

            foreach (var permission in permissions)
            {
                row.Permissions.Add(new PermissionReadModel(Guid.CreateVersion7(), permission));
            }

            return row;
        }
    }
}
