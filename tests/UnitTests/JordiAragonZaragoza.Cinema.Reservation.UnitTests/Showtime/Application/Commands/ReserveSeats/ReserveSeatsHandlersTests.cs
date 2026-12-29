namespace JordiAragonZaragoza.Cinema.Reservation.UnitTests.Showtime.Application.Commands.ReserveSeats
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Ardalis.Result;
    using AwesomeAssertions;
    using JordiAragonZaragoza.Cinema.Reservation.Auditorium.Domain;
    using JordiAragonZaragoza.Cinema.Reservation.Cinema.Domain;
    using JordiAragonZaragoza.Cinema.Reservation.Movie.Domain;
    using JordiAragonZaragoza.Cinema.Reservation.Showtime.Application.CommandHandlers.ReserveSeats;
    using JordiAragonZaragoza.Cinema.Reservation.Showtime.Application.CommandHandlers.ReserveSeatsOnBehalf;
    using JordiAragonZaragoza.Cinema.Reservation.Showtime.Application.Contracts.Commands;
    using JordiAragonZaragoza.Cinema.Reservation.Showtime.Domain;
    using JordiAragonZaragoza.Cinema.Reservation.User.Domain;
    using JordiAragonZaragoza.SharedKernel.Application.Contracts.Interfaces;
    using JordiAragonZaragoza.SharedKernel.Contracts;
    using JordiAragonZaragoza.SharedKernel.Contracts.Repositories;
    using NSubstitute;
    using Xunit;

    using ExecutionContext = JordiAragonZaragoza.SharedKernel.Application.Contracts.Interfaces.ExecutionContext;

    public sealed class ReserveSeatsHandlersTests
    {
        private readonly IRepository<Showtime, ShowtimeId> showtimeRepository = Substitute.For<IRepository<Showtime, ShowtimeId>>();
        private readonly IReadRepository<User, UserId> userRepository = Substitute.For<IReadRepository<User, UserId>>();
        private readonly IReservationManager reservationManager = Substitute.For<IReservationManager>();
        private readonly IDateTime dateTime = Substitute.For<IDateTime>();
        private readonly IReadRepository<Movie, MovieId> movieRepository = Substitute.For<IReadRepository<Movie, MovieId>>();
        private readonly IReadRepository<Auditorium, AuditoriumId> auditoriumRepository = Substitute.For<IReadRepository<Auditorium, AuditoriumId>>();
        private readonly IExecutionContextService executionContextService = Substitute.For<IExecutionContextService>();

        public ReserveSeatsHandlersTests()
        {
            var runtime = Runtime.Create(TimeSpan.FromHours(2));
            var movie = Movie.Add(
                new MovieId(Guid.NewGuid()),
                Title.Create("Test movie"),
                runtime,
                ExhibitionPeriod.Create(
                    StartingPeriod.Create(DateTimeOffset.UtcNow.AddDays(1)),
                    EndOfPeriod.Create(DateTimeOffset.UtcNow.AddDays(30)),
                    runtime));

            var auditorium = Auditorium.Create(
                new AuditoriumId(Guid.NewGuid()),
                new CinemaId(Guid.NewGuid()),
                Name.Create("Auditorium"),
                Rows.Create(1),
                SeatsPerRow.Create(1));

            var showtime = Showtime.Schedule(
                new ShowtimeId(Guid.NewGuid()),
                movie.Id,
                SessionDate.Create(DateTimeOffset.UtcNow.AddDays(2)),
                auditorium.Id);

            this.dateTime.UtcNow.Returns(DateTimeOffset.UtcNow);
            this.showtimeRepository.GetByIdAsync(Arg.Any<ShowtimeId>(), Arg.Any<CancellationToken>()).Returns(showtime);
            this.movieRepository.GetByIdAsync(Arg.Any<MovieId>(), Arg.Any<CancellationToken>()).Returns(movie);
            this.auditoriumRepository.GetByIdAsync(Arg.Any<AuditoriumId>(), Arg.Any<CancellationToken>()).Returns(auditorium);
            this.userRepository
                .GetByIdAsync(Arg.Any<UserId>(), Arg.Any<CancellationToken>())
                .Returns(call => User.Create(call.Arg<UserId>()));

            this.reservationManager
                .ReserveSeatsAsync(
                    Arg.Any<Showtime>(),
                    Arg.Any<IEnumerable<SeatId>>(),
                    Arg.Any<ReservationId>(),
                    Arg.Any<UserId>(),
                    Arg.Any<ReservationDate>(),
                    Arg.Any<CancellationToken>())
                .Returns(call => new Reservation(
                    call.Arg<ReservationId>(),
                    call.Arg<UserId>(),
                    call.Arg<IEnumerable<SeatId>>(),
                    call.Arg<ReservationDate>()));
        }

        [Fact]
        public async Task ReserveSeats_ShouldMakeTheActorTheOwner()
        {
            var actorId = Guid.NewGuid();
            this.SetActor(ActorType.User, ExecutionContext.CreateUserActorId(actorId));

            var result = await this.CreateSelfHandler().Handle(
                new ReserveSeatsCommand(Guid.NewGuid(), Guid.NewGuid(), [Guid.NewGuid()]),
                CancellationToken.None);

            result.IsSuccess.Should().BeTrue();
            await this.AssertOwnerAsync(new UserId(actorId));
        }

        [Fact]
        public async Task ReserveSeats_WhenTheActorIsNotAUser_ShouldBeForbidden()
        {
            this.SetActor(ActorType.System, ExecutionContext.CreateServiceActorId("tests"));

            var result = await this.CreateSelfHandler().Handle(
                new ReserveSeatsCommand(Guid.NewGuid(), Guid.NewGuid(), [Guid.NewGuid()]),
                CancellationToken.None);

            result.Status.Should().Be(ResultStatus.Forbidden);
        }

        [Fact]
        public async Task ReserveSeatsOnBehalf_ShouldMakeTheCustomerTheOwnerAndNotTheActor()
        {
            var staffId = Guid.NewGuid();
            var customerId = Guid.NewGuid();
            this.SetActor(ActorType.User, ExecutionContext.CreateUserActorId(staffId));

            var result = await this.CreateOnBehalfHandler().Handle(
                new ReserveSeatsOnBehalfCommand(Guid.NewGuid(), Guid.NewGuid(), [Guid.NewGuid()], customerId),
                CancellationToken.None);

            result.IsSuccess.Should().BeTrue();
            await this.AssertOwnerAsync(new UserId(customerId));
        }

        private async Task AssertOwnerAsync(UserId expectedOwner)
            => await this.reservationManager.Received(1).ReserveSeatsAsync(
                Arg.Any<Showtime>(),
                Arg.Any<IEnumerable<SeatId>>(),
                Arg.Any<ReservationId>(),
                Arg.Is<UserId>(owner => owner == expectedOwner),
                Arg.Any<ReservationDate>(),
                Arg.Any<CancellationToken>());

        private void SetActor(ActorType actorType, string actorId)
        {
            var context = new ExecutionContext(
                actorId,
                actorType,
                "tests",
                ExecutorType.Service,
                Guid.NewGuid(),
                null,
                new ScopeContext(Guid.NewGuid(), null, null));

            this.executionContextService.CurrentContext.Returns(context);
        }

        private ReserveSeatsCommandHandler CreateSelfHandler()
            => new(
                this.showtimeRepository,
                this.userRepository,
                this.reservationManager,
                this.dateTime,
                this.movieRepository,
                this.auditoriumRepository,
                this.executionContextService);

        private ReserveSeatsOnBehalfCommandHandler CreateOnBehalfHandler()
            => new(
                this.showtimeRepository,
                this.userRepository,
                this.reservationManager,
                this.dateTime,
                this.movieRepository,
                this.auditoriumRepository);
    }
}
