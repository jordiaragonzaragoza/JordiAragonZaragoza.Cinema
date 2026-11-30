namespace JordiAragonZaragoza.Cinema.Reservation.Partition.Application.CommandHandlers
{
    using Microsoft.Extensions.DependencyInjection;
    using JordiAragonZaragoza.SharedKernel.Application.Handlers;
    using JordiAragonZaragoza.Cinema.Reservation.Partition.Application.Contracts.Commands;
    using JordiAragonZaragoza.Cinema.Reservation.Partition.Application.CommandHandlers.RemovePartition;
    using JordiAragonZaragoza.Cinema.Reservation.Partition.Application.CommandHandlers.AddPartition;

    public static class PartitionCommandHandlersDependencyInjection
    {
        public static IServiceCollection AddPartitionCommandHandlers(this IServiceCollection services)
        {
            services.AddCommandHandler<AddPartitionCommand, AddPartitionCommandHandler>();
            services.AddCommandHandler<RemovePartitionCommand, RemovePartitionCommandHandler>();

            return services;
        }
    }
}