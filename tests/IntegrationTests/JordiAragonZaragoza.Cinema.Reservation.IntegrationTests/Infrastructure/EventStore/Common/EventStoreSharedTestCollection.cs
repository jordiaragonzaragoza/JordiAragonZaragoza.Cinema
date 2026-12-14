namespace JordiAragonZaragoza.Cinema.Reservation.IntegrationTests.Infrastructure.EventStore.Common
{
    using Xunit;

    [CollectionDefinition(nameof(EventStoreSharedTestCollection))]
    public sealed class EventStoreSharedTestCollection : ICollectionFixture<KurrentDbFixture>
    {
    }
}
