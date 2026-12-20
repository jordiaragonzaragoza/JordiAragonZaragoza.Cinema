namespace JordiAragonZaragoza.Cinema.Reservation.IntegrationTests.Infrastructure.EventStore.UnitOfWork
{
    using System;
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Ardalis.Result;
    using AwesomeAssertions;
    using JordiAragonZaragoza.Cinema.Reservation.Auditorium.Domain;
    using JordiAragonZaragoza.Cinema.Reservation.Cinema.Domain;
    using JordiAragonZaragoza.Cinema.Reservation.IntegrationTests.Infrastructure.EventStore.Common;
    using JordiAragonZaragoza.Cinema.Reservation.Movie.Domain;
    using JordiAragonZaragoza.Cinema.Reservation.Showtime.Domain;
    using JordiAragonZaragoza.SharedKernel.Application.Contracts.Interfaces;
    using JordiAragonZaragoza.SharedKernel.Infrastructure.EventStore;
    using JordiAragonZaragoza.SharedKernel.Infrastructure.EventStore.KurrentDb;
    using KurrentDB.Client;
    using Microsoft.Extensions.Logging.Abstractions;
    using NSubstitute;
    using Xunit;

    using ExecutionContext = JordiAragonZaragoza.SharedKernel.Application.Contracts.Interfaces.ExecutionContext;

    /// <summary>
    /// KurrentDbEventStore against a real KurrentDB: the atomic flush of the unit of work, the nested units of work
    /// of a reactor and the behaviour of a redelivered command. Every test uses its own tenant, so its streams are its own.
    /// </summary>
    [Collection(nameof(EventStoreSharedTestCollection))]
    public sealed class KurrentDbEventStoreTests
    {
        private readonly KurrentDBClient client;

        public KurrentDbEventStoreTests(KurrentDbFixture fixture)
        {
            this.client = (fixture ?? throw new ArgumentNullException(nameof(fixture))).Client;
        }

        [Fact]
        public async Task SaveChanges_WithSeveralAggregates_ShouldWriteAllOfThem()
        {
            var tenant = Guid.NewGuid();
            var auditorium = NewAuditorium();
            var movie = NewMovie();

            var store = this.NewStore(tenant);
            store.AppendChanges<Auditorium, AuditoriumId>(auditorium);
            store.AppendChanges<Movie, MovieId>(movie);
            await store.SaveChangesAsync();

            var reader = this.NewStore(tenant);
            (await reader.LoadAggregateAsync<Auditorium, AuditoriumId>(auditorium.Id)).Should().NotBeNull();
            (await reader.LoadAggregateAsync<Movie, MovieId>(movie.Id)).Should().NotBeNull();
        }

        // The point of the multi-stream append: a conflict on one stream must not leave the others written.
        [Fact]
        public async Task SaveChanges_WhenOneStreamConflicts_ShouldWriteNoneOfThem()
        {
            var tenant = Guid.NewGuid();
            var movie = NewMovie();

            var seed = this.NewStore(tenant);
            seed.AppendChanges<Movie, MovieId>(movie);
            await seed.SaveChangesAsync();

            // The unit of work loads the movie, and then another consumer moves its stream forward.
            var staleStore = this.NewStore(tenant);
            var stale = await staleStore.LoadAggregateAsync<Movie, MovieId>(movie.Id);
            stale!.ScheduleShowtime(NewShowtimeId());

            var otherStore = this.NewStore(tenant);
            var fresh = await otherStore.LoadAggregateAsync<Movie, MovieId>(movie.Id);
            fresh!.ScheduleShowtime(NewShowtimeId());
            otherStore.AppendChanges<Movie, MovieId>(fresh);
            await otherStore.SaveChangesAsync();

            var auditorium = NewAuditorium();
            staleStore.AppendChanges<Auditorium, AuditoriumId>(auditorium);
            staleStore.AppendChanges<Movie, MovieId>(stale);

            var act = async () => await staleStore.SaveChangesAsync();

            await act.Should().ThrowAsync<Exception>();
            (await this.NewStore(tenant).LoadAggregateAsync<Auditorium, AuditoriumId>(auditorium.Id))
                .Should().BeNull("the append is atomic: the auditorium must not be written when the movie conflicts");
        }

        // A reactor wraps the processing of an event in a unit of work and each command opens its own one.
        [Fact]
        public async Task NestedUnitOfWork_ShouldNotFlushUntilTheOutermostSucceeds()
        {
            var tenant = Guid.NewGuid();
            var auditorium = NewAuditorium();
            var store = this.NewStore(tenant);

            await store.ExecuteInTransactionAsync(async () =>
            {
                await store.ExecuteInTransactionAsync(() =>
                {
                    store.AppendChanges<Auditorium, AuditoriumId>(auditorium);
                    return Task.FromResult(Result.Success());
                });

                (await this.NewStore(tenant).LoadAggregateAsync<Auditorium, AuditoriumId>(auditorium.Id))
                    .Should().BeNull("a nested unit of work must not flush");

                return Result.Success();
            });

            (await this.NewStore(tenant).LoadAggregateAsync<Auditorium, AuditoriumId>(auditorium.Id))
                .Should().NotBeNull("the outermost unit of work flushes when it succeeds");
        }

        [Fact]
        public async Task OutermostUnitOfWork_WhenItFails_ShouldWriteNothing()
        {
            var tenant = Guid.NewGuid();
            var auditorium = NewAuditorium();
            var store = this.NewStore(tenant);

            var act = async () => await store.ExecuteInTransactionAsync<Result>(async () =>
            {
                await store.ExecuteInTransactionAsync(() =>
                {
                    store.AppendChanges<Auditorium, AuditoriumId>(auditorium);
                    return Task.FromResult(Result.Success());
                });

                throw new InvalidOperationException("A later handler failed.");
            });

            await act.Should().ThrowAsync<InvalidOperationException>();
            (await this.NewStore(tenant).LoadAggregateAsync<Auditorium, AuditoriumId>(auditorium.Id))
                .Should().BeNull("a failure before the flush leaves nothing written");
        }

        // A redelivery after a successful flush: the aggregate is reloaded and its idempotent command is a no-op.
        [Fact]
        public async Task RedeliveredCommand_ShouldNotAddEvents()
        {
            var tenant = Guid.NewGuid();
            var auditorium = NewAuditorium();
            var showtimeId = NewShowtimeId();

            var seed = this.NewStore(tenant);
            seed.AppendChanges<Auditorium, AuditoriumId>(auditorium);
            await seed.SaveChangesAsync();

            await this.ScheduleShowtimeAsync(tenant, auditorium.Id, showtimeId);
            await this.ScheduleShowtimeAsync(tenant, auditorium.Id, showtimeId);

            (await this.CountEventsAsync(typeof(Auditorium), auditorium.Id, tenant))
                .Should().Be(2, "the creation and one scheduling: the redelivery changes nothing");
        }

        // Two consumers process the same event at the same time: both flush the same changes, with the same
        // deterministic ids and the same expected revision. Both must end well and the change is written once.
        [Fact]
        public async Task SaveChanges_WhenTwoConsumersFlushTheSameChangesAtTheSameTime_ShouldWriteThemOnce()
        {
            var tenant = Guid.NewGuid();
            var cause = Guid.NewGuid();
            var showtimeId = NewShowtimeId();
            var movie = NewMovie();

            var seed = this.NewStore(tenant);
            seed.AppendChanges<Movie, MovieId>(movie);
            await seed.SaveChangesAsync();

            var firstStore = this.NewStore(tenant, cause);
            var secondStore = this.NewStore(tenant, cause);

            foreach (var store in new[] { firstStore, secondStore })
            {
                var loaded = await store.LoadAggregateAsync<Movie, MovieId>(movie.Id);
                loaded!.ScheduleShowtime(showtimeId);
                store.AppendChanges<Movie, MovieId>(loaded);
            }

            var act = () => Task.WhenAll(firstStore.SaveChangesAsync(), secondStore.SaveChangesAsync());

            await act.Should().NotThrowAsync();
            (await this.CountEventsAsync(typeof(Movie), movie.Id, tenant))
                .Should().Be(2, "the creation and one scheduling: the duplicate is not written");
        }

        // Several events of the same type written by one cause must not share an id.
        [Fact]
        public async Task CausedEventsOfTheSameType_ShouldGetDifferentIds()
        {
            var tenant = Guid.NewGuid();
            var movie = NewMovie();
            movie.ScheduleShowtime(NewShowtimeId());
            movie.ScheduleShowtime(NewShowtimeId());

            var store = this.NewStore(tenant, causationId: Guid.NewGuid());
            store.AppendChanges<Movie, MovieId>(movie);
            await store.SaveChangesAsync();

            var ids = await this.ReadIdsAsync(typeof(Movie), movie.Id, tenant);

            ids.Should().HaveCount(3);
            ids.Should().OnlyHaveUniqueItems();
        }

        private static Auditorium NewAuditorium()
            => Auditorium.Create(
                new AuditoriumId(Guid.NewGuid()),
                new CinemaId(Guid.NewGuid()),
                Name.Create("Auditorium"),
                Rows.Create(1),
                SeatsPerRow.Create(1));

        private static Movie NewMovie()
        {
            var runtime = Runtime.Create(TimeSpan.FromHours(2));

            return Movie.Add(
                new MovieId(Guid.NewGuid()),
                Title.Create("Test movie"),
                runtime,
                ExhibitionPeriod.Create(
                    StartingPeriod.Create(DateTimeOffset.UtcNow.AddDays(1)),
                    EndOfPeriod.Create(DateTimeOffset.UtcNow.AddDays(30)),
                    runtime));
        }

        private static ShowtimeId NewShowtimeId()
            => new(Guid.NewGuid());

        // A new store is a new unit of work: what a reactor gets for each event it processes.
        private KurrentDbEventStore NewStore(Guid tenantId, Guid? causationId = null)
        {
            var context = new ExecutionContext(
                ExecutionContext.CreateServiceActorId("integration-tests"),
                ActorType.System,
                "integration-tests",
                ExecutorType.Worker,
                Guid.NewGuid(),
                causationId,
                new ScopeContext(tenantId, null, null));

            var executionContextService = Substitute.For<IExecutionContextService>();
            executionContextService.CurrentContext.Returns(context);

            return new KurrentDbEventStore(
                this.client,
                executionContextService,
                NullLogger<KurrentDbEventStore>.Instance);
        }

        private async Task ScheduleShowtimeAsync(Guid tenantId, AuditoriumId auditoriumId, ShowtimeId showtimeId)
        {
            var store = this.NewStore(tenantId);

            await store.ExecuteInTransactionAsync(async () =>
            {
                var auditorium = await store.LoadAggregateAsync<Auditorium, AuditoriumId>(auditoriumId);
                auditorium!.ScheduleShowtime(showtimeId);
                store.AppendChanges<Auditorium, AuditoriumId>(auditorium);

                return Result.NoContent();
            });
        }

        private async Task<int> CountEventsAsync(Type aggregateType, object aggregateId, Guid tenantId)
            => (await this.ReadIdsAsync(aggregateType, aggregateId, tenantId)).Count;

        private async Task<List<Uuid>> ReadIdsAsync(Type aggregateType, object aggregateId, Guid tenantId)
        {
            var ids = new List<Uuid>();
            var streamName = StreamNameMapper.ToStreamId(aggregateType, aggregateId, tenantId);

            await foreach (var resolvedEvent in this.client.ReadStreamAsync(Direction.Forwards, streamName, StreamPosition.Start))
            {
                ids.Add(resolvedEvent.Event.EventId);
            }

            return ids;
        }
    }
}
