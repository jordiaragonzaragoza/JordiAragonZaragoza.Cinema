namespace JordiAragonZaragoza.Cinema.Reservation.Tenant.Application.CommandHandlers
{
    using Microsoft.Extensions.DependencyInjection;
    using JordiAragonZaragoza.SharedKernel.Application.Handlers;
    using JordiAragonZaragoza.Cinema.Reservation.Tenant.Application.Contracts.Commands;
    using JordiAragonZaragoza.Cinema.Reservation.Tenant.Application.CommandHandlers.RemoveTenant;
    using JordiAragonZaragoza.Cinema.Reservation.Tenant.Application.CommandHandlers.AddTenant;

    public static class TenantCommandHandlersDependencyInjection
    {
        public static IServiceCollection AddTenantCommandHandlers(this IServiceCollection services)
        {
            services.AddCommandHandler<AddTenantCommand, AddTenantCommandHandler>();
            services.AddCommandHandler<RemoveTenantCommand, RemoveTenantCommandHandler>();

            return services;
        }
    }
}