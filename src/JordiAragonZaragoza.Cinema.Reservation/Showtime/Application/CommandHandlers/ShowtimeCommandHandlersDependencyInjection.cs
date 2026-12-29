namespace JordiAragonZaragoza.Cinema.Reservation.Showtime.Application.CommandHandlers
{
    using JordiAragonZaragoza.Cinema.Reservation.Showtime.Application.CommandHandlers.CancelReservation;
    using JordiAragonZaragoza.Cinema.Reservation.Showtime.Application.CommandHandlers.CancelShowtime;
    using JordiAragonZaragoza.Cinema.Reservation.Showtime.Application.CommandHandlers.EndShowtime;
    using JordiAragonZaragoza.Cinema.Reservation.Showtime.Application.CommandHandlers.ExpireReservedSeats;
    using JordiAragonZaragoza.Cinema.Reservation.Showtime.Application.CommandHandlers.PurchaseReservation;
    using JordiAragonZaragoza.Cinema.Reservation.Showtime.Application.CommandHandlers.ReserveSeats;
    using JordiAragonZaragoza.Cinema.Reservation.Showtime.Application.CommandHandlers.ReserveSeatsOnBehalf;
    using JordiAragonZaragoza.Cinema.Reservation.Showtime.Application.CommandHandlers.ScheduleShowtime;
    using JordiAragonZaragoza.Cinema.Reservation.Showtime.Application.Contracts.Commands;
    using JordiAragonZaragoza.Cinema.Reservation.Showtime.Application.Contracts.Queries;
    using JordiAragonZaragoza.SharedKernel.Application.Handlers;
    using Microsoft.Extensions.DependencyInjection;

    public static class ShowtimeCommandHandlersDependencyInjection
    {
        public static IServiceCollection AddShowtimeCommandHandlers(this IServiceCollection services)
        {
            services.AddCommandHandler<ScheduleShowtimeCommand, ScheduleShowtimeCommandHandler>();
            services.AddCommandHandler<CancelShowtimeCommand, CancelShowtimeCommandHandler>();
            services.AddCommandHandler<EndShowtimeCommand, EndShowtimeCommandHandler>();
            services.AddCommandHandler<ExpireReservedSeatsCommand, ExpireReservedSeatsCommandHandler>();
            services.AddCommandHandler<CancelReservationCommand, CancelReservationCommandHandler>();
            services.AddCommandHandler<PurchaseReservationCommand, PurchaseReservationCommandHandler>();
            services.AddCommandHandler<ReserveSeatsCommand, ReservationOutputDto, ReserveSeatsCommandHandler>();
            services.AddCommandHandler<ReserveSeatsOnBehalfCommand, ReservationOutputDto, ReserveSeatsOnBehalfCommandHandler>();

            return services;
        }
    }
}