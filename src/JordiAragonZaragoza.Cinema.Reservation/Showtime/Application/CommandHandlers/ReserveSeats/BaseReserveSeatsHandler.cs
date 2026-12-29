namespace JordiAragonZaragoza.Cinema.Reservation.Showtime.Application.CommandHandlers.ReserveSeats
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Ardalis.Result;
    using JordiAragonZaragoza.Cinema.Reservation.Auditorium.Application.Contracts.Queries;
    using JordiAragonZaragoza.Cinema.Reservation.Auditorium.Domain;
    using JordiAragonZaragoza.Cinema.Reservation.Movie.Domain;
    using JordiAragonZaragoza.Cinema.Reservation.Showtime.Application.Contracts.Queries;
    using JordiAragonZaragoza.Cinema.Reservation.Showtime.Domain;
    using JordiAragonZaragoza.Cinema.Reservation.User.Domain;
    using JordiAragonZaragoza.SharedKernel.Contracts;
    using JordiAragonZaragoza.SharedKernel.Contracts.Repositories;
    using JordiAragonZaragoza.SharedKernel.Domain.Exceptions;

    /// <summary>
    /// The use case of reserving seats, shared by the two commands that start it: reserving for oneself and reserving on
    /// behalf of a customer. They differ in who the owner of the reservation is and who is allowed to ask for it; the
    /// owner is decided by the handler of each command and the rest is the same.
    /// </summary>
    public abstract class BaseReserveSeatsHandler
    {
        private readonly IRepository<Showtime, ShowtimeId> showtimeRepository;
        private readonly IReadRepository<User, UserId> userRepository;
        private readonly IDateTime dateTime;
        private readonly IReservationManager reservationManager;
        private readonly IReadRepository<Movie, MovieId> movieRepository;
        private readonly IReadRepository<Auditorium, AuditoriumId> auditoriumRepository;

        protected BaseReserveSeatsHandler(
            IRepository<Showtime, ShowtimeId> showtimeRepository,
            IReadRepository<User, UserId> userRepository,
            IReservationManager reservationManager,
            IDateTime dateTime,
            IReadRepository<Movie, MovieId> movieRepository,
            IReadRepository<Auditorium, AuditoriumId> auditoriumRepository)
        {
            this.showtimeRepository = showtimeRepository ?? throw new ArgumentNullException(nameof(showtimeRepository));
            this.userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
            this.reservationManager = reservationManager ?? throw new ArgumentNullException(nameof(reservationManager));
            this.dateTime = dateTime ?? throw new ArgumentNullException(nameof(dateTime));
            this.movieRepository = movieRepository ?? throw new ArgumentNullException(nameof(movieRepository));
            this.auditoriumRepository = auditoriumRepository ?? throw new ArgumentNullException(nameof(auditoriumRepository));
        }

        protected async Task<Result<ReservationOutputDto>> ReserveAsync(
            Guid ownerId,
            Guid reservationId,
            Guid showtimeId,
            IEnumerable<Guid> seatsIds,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(seatsIds);

            var existingUser = await this.userRepository.GetByIdAsync(new UserId(ownerId), cancellationToken);
            if (existingUser is null)
            {
                return Result.NotFound($"{nameof(User)}: {ownerId} not found.");
            }

            var existingShowtime = await this.showtimeRepository.GetByIdAsync(new ShowtimeId(showtimeId), cancellationToken);
            if (existingShowtime is null)
            {
                return Result.NotFound($"{nameof(Showtime)}: {showtimeId} not found.");
            }

            var desiredSeatsIds = Map(seatsIds);

            // Make the reserve.
            var newReservation = await this.reservationManager.ReserveSeatsAsync(
                existingShowtime,
                desiredSeatsIds,
                new ReservationId(reservationId),
                new UserId(ownerId),
                ReservationDate.Create(this.dateTime.UtcNow),
                cancellationToken);

            await this.showtimeRepository.UpdateAsync(existingShowtime, cancellationToken);

            // Prepare command response to avoid delays on eventual consistency.
            // This may change if pure DDD commands are used.
            var existingMovie = await this.movieRepository.GetByIdAsync(existingShowtime.MovieId, cancellationToken);
            if (existingMovie is null)
            {
                throw new NotFoundException(nameof(Movie), existingShowtime.MovieId.ToString()!);
            }

            var existingAuditorium = await this.auditoriumRepository.GetByIdAsync(existingShowtime.AuditoriumId, cancellationToken);
            if (existingAuditorium is null)
            {
                throw new NotFoundException(nameof(Auditorium), existingShowtime.AuditoriumId.ToString()!);
            }

            var seats = existingAuditorium.Seats.Where(seat => desiredSeatsIds.Contains(seat.Id));

            var seatsOutputDto = seats.Select(seat
                => new SeatOutputDto(seat.Id, seat.Row, seat.SeatNumber));

            var reservationOutputDto = new ReservationOutputDto(
                newReservation.Id,
                ownerId,
                existingShowtime.Id,
                existingShowtime.SessionDateOnUtc,
                existingAuditorium.Name,
                existingMovie.Title,
                seatsOutputDto,
                newReservation.IsPurchased);

            return Result.Created(reservationOutputDto);
        }

        private static List<SeatId> Map(IEnumerable<Guid> seatIds)
            => seatIds.Select(id => new SeatId(id)).ToList();
    }
}
