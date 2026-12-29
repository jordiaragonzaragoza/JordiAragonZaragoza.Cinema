namespace JordiAragonZaragoza.Cinema.Reservation.Showtime.Application.CommandHandlers.ReserveSeatsOnBehalf
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Ardalis.Result;
    using JordiAragonZaragoza.Cinema.Reservation.Auditorium.Domain;
    using JordiAragonZaragoza.Cinema.Reservation.Movie.Domain;
    using JordiAragonZaragoza.Cinema.Reservation.Showtime.Application.CommandHandlers.ReserveSeats;
    using JordiAragonZaragoza.Cinema.Reservation.Showtime.Application.Contracts.Commands;
    using JordiAragonZaragoza.Cinema.Reservation.Showtime.Application.Contracts.Queries;
    using JordiAragonZaragoza.Cinema.Reservation.Showtime.Domain;
    using JordiAragonZaragoza.Cinema.Reservation.User.Domain;
    using JordiAragonZaragoza.SharedKernel.Application.Contracts.Interfaces;
    using JordiAragonZaragoza.SharedKernel.Contracts;
    using JordiAragonZaragoza.SharedKernel.Contracts.Repositories;

    /// <summary>
    /// Reserves seats in the name of a customer: the owner is the customer of the request. Who is allowed to do it is
    /// decided by the authorization of the command; who did it stays in the metadata of the event.
    /// </summary>
    public sealed class ReserveSeatsOnBehalfCommandHandler : BaseReserveSeatsHandler, ICommandHandler<ReserveSeatsOnBehalfCommand, ReservationOutputDto>
    {
        public ReserveSeatsOnBehalfCommandHandler(
            IRepository<Showtime, ShowtimeId> showtimeRepository,
            IReadRepository<User, UserId> userRepository,
            IReservationManager reservationManager,
            IDateTime dateTime,
            IReadRepository<Movie, MovieId> movieRepository,
            IReadRepository<Auditorium, AuditoriumId> auditoriumRepository)
            : base(showtimeRepository, userRepository, reservationManager, dateTime, movieRepository, auditoriumRepository)
        {
        }

        public async Task<Result<ReservationOutputDto>> Handle(ReserveSeatsOnBehalfCommand request, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request, nameof(request));

            return await this.ReserveAsync(
                request.CustomerId,
                request.ReservationId,
                request.ShowtimeId,
                request.SeatsIds,
                cancellationToken);
        }
    }
}
