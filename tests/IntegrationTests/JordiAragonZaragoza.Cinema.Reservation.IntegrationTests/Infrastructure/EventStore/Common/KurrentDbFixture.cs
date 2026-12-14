namespace JordiAragonZaragoza.Cinema.Reservation.IntegrationTests.Infrastructure.EventStore.Common
{
    using System;
    using System.Threading.Tasks;
    using JordiAragonZaragoza.Cinema.SharedKernel;
    using KurrentDB.Client;
    using Testcontainers.KurrentDb;
    using Xunit;

    /// <summary>
    /// A real KurrentDB in a container, shared by every event store integration test.
    /// The tests isolate themselves with unique stream names, so nothing has to be reset between them.
    /// Use the same server version as production: the multi-stream append needs KurrentDB 25.1 or later.
    /// </summary>
    public sealed class KurrentDbFixture : IAsyncLifetime
    {
        private readonly KurrentDbContainer container =
            new KurrentDbBuilder($"{Constants.KurrentDbImage}:{Constants.KurrentDbArmImageTag}")
                .WithName($"kurrentdb.cinema.eventstore.integrationtests-{Guid.CreateVersion7():N}")
                .WithAutoRemove(true)
                .Build();

        public KurrentDBClient Client { get; private set; } = default!;

        public async Task InitializeAsync()
        {
            await this.container.StartAsync();

            this.Client = this.CreateClient();
        }

        /// <summary>
        /// Creates an additional client with its own connection, to simulate another consumer process.
        /// </summary>
        /// <returns>A new client. The caller disposes it.</returns>
        public KurrentDBClient CreateClient()
            => new(KurrentDBClientSettings.Create(this.container.GetConnectionString()));

        public async Task DisposeAsync()
        {
            if (this.Client is not null)
            {
                await this.Client.DisposeAsync();
            }

            await this.container.DisposeAsync();
        }
    }
}
