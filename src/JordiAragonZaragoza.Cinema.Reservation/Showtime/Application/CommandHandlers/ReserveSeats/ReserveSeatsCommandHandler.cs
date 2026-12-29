namespace JordiAragonZaragoza.Cinema.Reservation.Showtime.Application.CommandHandlers.ReserveSeats
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Ardalis.Result;
    using JordiAragonZaragoza.Cinema.Reservation.Auditorium.Domain;
    using JordiAragonZaragoza.Cinema.Reservation.Movie.Domain;
    using JordiAragonZaragoza.Cinema.Reservation.Showtime.Application.Contracts.Commands;
    using JordiAragonZaragoza.Cinema.Reservation.Showtime.Application.Contracts.Queries;
    using JordiAragonZaragoza.Cinema.Reservation.Showtime.Domain;
    using JordiAragonZaragoza.Cinema.Reservation.User.Domain;
    using JordiAragonZaragoza.SharedKernel.Application.Contracts.Interfaces;
    using JordiAragonZaragoza.SharedKernel.Contracts;
    using JordiAragonZaragoza.SharedKernel.Contracts.Repositories;

    /// <summary>
    /// Reserves seats for the user who asks for it: the owner is the actor of the execution context.
    /// </summary>
    public sealed class ReserveSeatsCommandHandler : BaseReserveSeatsHandler, ICommandHandler<ReserveSeatsCommand, ReservationOutputDto>
    {
        private readonly IExecutionContextService executionContextService;

        public ReserveSeatsCommandHandler(
            IRepository<Showtime, ShowtimeId> showtimeRepository,
            IReadRepository<User, UserId> userRepository,
            IReservationManager reservationManager,
            IDateTime dateTime,
            IReadRepository<Movie, MovieId> movieRepository,
            IReadRepository<Auditorium, AuditoriumId> auditoriumRepository,
            IExecutionContextService executionContextService)
            : base(showtimeRepository, userRepository, reservationManager, dateTime, movieRepository, auditoriumRepository)
        {
            this.executionContextService = executionContextService ?? throw new ArgumentNullException(nameof(executionContextService));
        }

        public async Task<Result<ReservationOutputDto>> Handle(ReserveSeatsCommand request, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request, nameof(request));

            // The owner comes from who is asking, never from the request. The domain service does not know the execution
            // context (who calls is an application concern) and receives the owner that this use case decides.
            var context = this.executionContextService.CurrentContext;
            if (context is null || context.ActorType != ActorType.User)
            {
                return Result.Forbidden("Only a user can reserve seats for themselves.");
            }

            return await this.ReserveAsync(
                context.GetUserActorId(),
                request.ReservationId,
                request.ShowtimeId,
                request.SeatsIds,
                cancellationToken);
        }
    }
}
