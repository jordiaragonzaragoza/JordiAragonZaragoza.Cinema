namespace JordiAragonZaragoza.Cinema.Reservation.IntegrationTests.Infrastructure.EventStore.Idempotency
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using System.Threading.Tasks;
    using AwesomeAssertions;
    using JordiAragonZaragoza.Cinema.Reservation.IntegrationTests.Infrastructure.EventStore.Common;
    using KurrentDB.Client;
    using Xunit;
    using Xunit.Abstractions;

    /// <summary>
    /// Document what KurrentDB really does with repeated event ids and with atomic multi-stream appends, because
    /// the reactor relies on it: the event ids of the events it causes are deterministic, and the unit of work
    /// flushes every aggregate in one multi-stream append.
    /// <para>
    /// The invariant that matters is "an event is stored once". What each concurrent attempt returns (success, a
    /// timeout, a conflict) is only logged: the reactor treats any failure as a retry, and the retry is a no-op
    /// thanks to the idempotent aggregates. A failure of an invariant means the analysis has to be revisited.
    /// </para>
    /// </summary>
    [Collection(nameof(EventStoreSharedTestCollection))]
    public sealed class KurrentDbIdempotencyTests
    {
        // The server may report a timeout for a duplicate that it is still resolving ("please try again after
        // 5 seconds"): wait for any late commit before counting, otherwise a late duplicate would go unnoticed.
        private static readonly TimeSpan SettleTime = TimeSpan.FromSeconds(6);

        private readonly KurrentDbFixture fixture;
        private readonly ITestOutputHelper outputHelper;

        public KurrentDbIdempotencyTests(KurrentDbFixture fixture, ITestOutputHelper outputHelper)
        {
            this.fixture = fixture ?? throw new ArgumentNullException(nameof(fixture));
            this.outputHelper = outputHelper ?? throw new ArgumentNullException(nameof(outputHelper));
        }

        private KurrentDBClient Client => this.fixture.Client;

        // A client-level retry of the append, or a redelivery that loaded the aggregate at the same version.
        [Fact]
        public async Task AppendToStream_SameEventIdAndSameExpectedRevision_ShouldBeStoredOnce()
        {
            var stream = NewStreamName();
            var id = Uuid.NewUuid();

            await this.Client.AppendToStreamAsync(stream, StreamState.NoStream, [NewEvent(id)]);
            await this.Client.AppendToStreamAsync(stream, StreamState.NoStream, [NewEvent(id)]);

            (await this.ReadIdsAsync(stream)).Should().HaveCount(1);
        }

        // Two consumers that process the same event at the same time. The invariant is that it is stored once.
        [Fact]
        public async Task AppendToStream_ConcurrentDuplicates_ShouldBeStoredOnce()
        {
            var stream = NewStreamName();
            var id = Uuid.NewUuid();

            await this.RunConcurrentlyAsync(
                async () => await this.Client.AppendToStreamAsync(stream, StreamState.NoStream, [NewEvent(id)]),
                async () => await this.Client.AppendToStreamAsync(stream, StreamState.NoStream, [NewEvent(id)]));

            await Task.Delay(SettleTime);

            (await this.ReadIdsAsync(stream)).Should().HaveCount(1, "a duplicate must never be persisted");
        }

        // The same, with a client of its own for each consumer, to rule out that the two attempts share one
        // gRPC channel (the append stream of a client is multiplexed).
        [Fact]
        public async Task AppendToStream_ConcurrentDuplicatesFromTwoClients_ShouldBeStoredOnce()
        {
            await using var otherClient = this.fixture.CreateClient();
            var stream = NewStreamName();
            var id = Uuid.NewUuid();

            await this.RunConcurrentlyAsync(
                async () => await this.Client.AppendToStreamAsync(stream, StreamState.NoStream, [NewEvent(id)]),
                async () => await otherClient.AppendToStreamAsync(stream, StreamState.NoStream, [NewEvent(id)]));

            await Task.Delay(SettleTime);

            (await this.ReadIdsAsync(stream)).Should().HaveCount(1, "a duplicate must never be persisted");
        }

        // Baseline: two concurrent writes of DIFFERENT events with the same expected revision. One must win and the
        // other must fail with a conflict. If this one also times out, the timeouts come from the test environment
        // and not from the duplicated ids.
        [Fact]
        public async Task AppendToStream_ConcurrentConflictingWrites_ShouldStoreOnlyOne()
        {
            var stream = NewStreamName();

            await this.RunConcurrentlyAsync(
                async () => await this.Client.AppendToStreamAsync(stream, StreamState.NoStream, [NewEvent(Uuid.NewUuid())]),
                async () => await this.Client.AppendToStreamAsync(stream, StreamState.NoStream, [NewEvent(Uuid.NewUuid())]));

            await Task.Delay(SettleTime);

            (await this.ReadIdsAsync(stream)).Should().HaveCount(1, "optimistic concurrency lets only one write win");
        }

        // The aggregate was reloaded after the first commit, so the expected revision is the current one:
        // what a sequential redelivery looks like. Expectation: the server appends it again, so the idempotency
        // of that case has to live in the domain.
        [Fact]
        public async Task AppendToStream_SameEventIdAfterReloadingTheAggregate_IsAppendedAgain()
        {
            var stream = NewStreamName();
            var id = Uuid.NewUuid();

            await this.Client.AppendToStreamAsync(stream, StreamState.NoStream, [NewEvent(id)]);
            await this.Client.AppendToStreamAsync(stream, StreamState.StreamRevision(0), [NewEvent(id)]);

            (await this.ReadIdsAsync(stream)).Should().HaveCount(
                2,
                "if the server de-duplicates by event id whatever the expected revision, the analysis changes");
        }

        // Two events of the same type caused by the same cause get the same deterministic id.
        [Fact]
        public async Task AppendToStream_SameEventIdTwiceInOneBatch_AreBothStored()
        {
            var stream = NewStreamName();
            var id = Uuid.NewUuid();

            await this.Client.AppendToStreamAsync(stream, StreamState.NoStream, [NewEvent(id), NewEvent(id)]);

            (await this.ReadIdsAsync(stream)).Should().HaveCount(
                2,
                "if one of them is silently dropped, the ids of the caused events must include a discriminator");
        }

        // The contract that the unit of work relies on: a conflict on any stream makes the append throw and
        // leaves the other streams untouched. If it does not throw, SaveChangesAsync must inspect the response.
        [Fact]
        public async Task MultiStreamAppend_WhenOneStreamConflicts_ShouldThrowAndWriteNothing()
        {
            var streamA = NewStreamName();
            var streamB = NewStreamName();

            await this.Client.AppendToStreamAsync(streamB, StreamState.NoStream, [NewEvent(Uuid.NewUuid())]);

            var act = async () => await this.Client.MultiStreamAppendAsync(ToAsyncEnumerable(
                new AppendStreamRequest(streamA, StreamState.NoStream, [NewEvent(Uuid.NewUuid())]),
                new AppendStreamRequest(streamB, StreamState.NoStream, [NewEvent(Uuid.NewUuid())])));

            var exception = (await act.Should().ThrowAsync<Exception>()).Which;
            this.outputHelper.WriteLine($"A conflict is reported as {exception.GetType().FullName}: {exception.Message}");

            (await this.StreamExistsAsync(streamA)).Should().BeFalse("the append is atomic: no stream may be written");
        }

        // Same as the single-stream case: does the multi-stream append recognise a repeated write?
        [Fact]
        public async Task MultiStreamAppend_SameEventIdAndSameExpectedRevision_ShouldBeStoredOnce()
        {
            var stream = NewStreamName();
            var id = Uuid.NewUuid();

            await this.Client.MultiStreamAppendAsync(ToAsyncEnumerable(
                new AppendStreamRequest(stream, StreamState.NoStream, [NewEvent(id)])));
            await this.Client.MultiStreamAppendAsync(ToAsyncEnumerable(
                new AppendStreamRequest(stream, StreamState.NoStream, [NewEvent(id)])));

            (await this.ReadIdsAsync(stream)).Should().HaveCount(
                1,
                "if this throws or stores two events, a duplicate is not idempotent with the multi-stream append");
        }

        // Concurrent duplicates through the multi-stream append, which is what the unit of work uses.
        [Fact]
        public async Task MultiStreamAppend_ConcurrentDuplicates_ShouldBeStoredOnce()
        {
            var stream = NewStreamName();
            var id = Uuid.NewUuid();

            await this.RunConcurrentlyAsync(
                async () => await this.Client.MultiStreamAppendAsync(ToAsyncEnumerable(
                    new AppendStreamRequest(stream, StreamState.NoStream, [NewEvent(id)]))),
                async () => await this.Client.MultiStreamAppendAsync(ToAsyncEnumerable(
                    new AppendStreamRequest(stream, StreamState.NoStream, [NewEvent(id)]))));

            await Task.Delay(SettleTime);

            (await this.ReadIdsAsync(stream)).Should().HaveCount(1, "a duplicate must never be persisted");
        }

        private static string NewStreamName()
            => $"idempotency-{Guid.NewGuid():N}";

        // The multi-stream append rejects events without metadata: it must be a JSON object with string values.
        private static EventData NewEvent(Uuid id)
            => new(id, "idempotency-test-event", Encoding.UTF8.GetBytes("{}"), Encoding.UTF8.GetBytes("{}"));

        private static async IAsyncEnumerable<AppendStreamRequest> ToAsyncEnumerable(params AppendStreamRequest[] requests)
        {
            foreach (var request in requests)
            {
                yield return request;
            }

            await Task.CompletedTask;
        }

        private static async Task<string> TryAsync(Func<Task> operation)
        {
#pragma warning disable CA1031 // No capture tipos de excepción generales.

            try
            {
                await operation();
                return "succeeded";
            }
            catch (Exception exception)
            {
                return $"{exception.GetType().Name}: {exception.Message}";
            }
#pragma warning restore CA1031 // No capture tipos de excepción generales.

        }

        // Runs the operations at the same time and logs how each one ended: the outcome of the loser is
        // information, not an assertion.
        private async Task RunConcurrentlyAsync(params Func<Task>[] operations)
        {
            var outcomes = await Task.WhenAll(operations.Select(TryAsync));

            for (var index = 0; index < outcomes.Length; index++)
            {
                this.outputHelper.WriteLine($"Attempt {index + 1}: {outcomes[index]}");
            }
        }

        private async Task<bool> StreamExistsAsync(string stream)
        {
            var result = this.Client.ReadStreamAsync(Direction.Forwards, stream, StreamPosition.Start);

            return await result.ReadState == ReadState.Ok;
        }

        private async Task<List<Uuid>> ReadIdsAsync(string stream)
        {
            var ids = new List<Uuid>();

            await foreach (var resolvedEvent in this.Client.ReadStreamAsync(Direction.Forwards, stream, StreamPosition.Start))
            {
                ids.Add(resolvedEvent.Event.EventId);
            }

            return ids;
        }
    }
}
