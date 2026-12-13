namespace JordiAragonZaragoza.Cinema.Reservation.UnitTests.Movie.Domain
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using AwesomeAssertions;
    using JordiAragonZaragoza.Cinema.Reservation.Movie.Domain;
    using JordiAragonZaragoza.Cinema.Reservation.Movie.Domain.Events;
    using JordiAragonZaragoza.Cinema.Reservation.Showtime.Domain;
    using JordiAragonZaragoza.Cinema.Reservation.TestUtilities.Domain;
    using JordiAragonZaragoza.SharedKernel.Domain.Exceptions;
    using Xunit;

    public sealed class MovieTests
    {
        public static IEnumerable<object[]> InvalidArgumentsAddMovie()
        {
            var id = Constants.Movie.Id;
            var title = Constants.Movie.Title;
            var runtime = Constants.Movie.Runtime;
            var exhibitionPeriod = Constants.Movie.ExhibitionPeriod;

            var idValues = new object[] { default!, id };
            var titleValues = new object[] { default!, title };
            var runtimeValues = new object[] { default!, runtime };
            var exhibitionPeriodValues = new object[] { default!, exhibitionPeriod };

            foreach (var idValue in idValues)
            {
                foreach (var titleValue in titleValues)
                {
                    foreach (var runtimeValue in runtimeValues)
                    {
                        foreach (var exhibitionPeriodValue in exhibitionPeriodValues)
                        {
                            if (idValue != null && idValue.Equals(id) &&
                                    titleValue != null && titleValue.Equals(title) &&
                                    runtimeValue != null && runtimeValue.Equals(runtime) &&
                                    exhibitionPeriodValue != null && exhibitionPeriodValue.Equals(exhibitionPeriod))
                            {
                                continue;
                            }

                            yield return new object[] { idValue!, titleValue!, runtimeValue!, exhibitionPeriodValue! };
                        }
                    }
                }
            }
        }

        [Fact]
        public void AddMovie_WhenHavingValidArguments_ShouldCreateMovieAndAddMovieCreatedEvent()
        {
            // Arrange
            var id = Constants.Movie.Id;
            var title = Constants.Movie.Title;
            var runtime = Constants.Movie.Runtime;
            var exhibitionPeriod = Constants.Movie.ExhibitionPeriod;

            // Act
            var movie = Movie.Add(id, title, runtime, exhibitionPeriod);

            // Assert
            movie.Should().NotBeNull();
            movie.Id.Should().Be(id);
            movie.Title.Should().Be(title);
            movie.Runtime.Should().Be(runtime);
            movie.ExhibitionPeriod.Should().Be(exhibitionPeriod);

            movie.Events.Should()
                              .ContainSingle(x => x is MovieAddedEvent)
                              .Which.Should().BeOfType<MovieAddedEvent>()
                              .Which.Should().Match<MovieAddedEvent>(e =>
                                                                            e.AggregateId == id &&
                                                                            e.Title == title &&
                                                                            e.Runtime == runtime &&
                                                                            e.StartingExhibitionPeriodOnUtc == exhibitionPeriod.StartingPeriodOnUtc &&
                                                                            e.EndOfExhibitionPeriodOnUtc == exhibitionPeriod.EndOfPeriodOnUtc);
        }

        [Theory]
        [MemberData(nameof(InvalidArgumentsAddMovie))]
        public void AddMovie_WhenHavingInvalidArguments_ShouldThrowException(
            MovieId id,
            Title title,
            Runtime runtime,
            ExhibitionPeriod exhibitionPeriod)
        {
            // Act
            Func<Movie> movie = () => Movie.Add(id, title, runtime, exhibitionPeriod);

            // Assert
            movie.Should().Throw<Exception>();
        }

        [Fact]
        public void RemoveMovie_WhenHavingValidArguments_ShouldAddMovieRemovedEvent()
        {
            // Arrange.
            var movie = CreateMovieUtils.Create();

            // Act.
            movie.Remove();

            movie.Events.Should()
                              .ContainSingle(x => x is MovieRemovedEvent)
                              .Which.Should().BeOfType<MovieRemovedEvent>()
                              .Which.Should().Match<MovieRemovedEvent>(e => e.AggregateId == movie.Id);
        }

        [Fact]
        public void AddActiveShowtimeToMovie_WhenShowtimeIdIsValid_ShouldAddShowtimeIdAndAddActiveShowtimeAddedEvent()
        {
            // Arrange.
            var movie = CreateMovieUtils.Create();
            var showtimeId = Constants.Showtime.Id;

            // Act.
            movie.ScheduleShowtime(showtimeId);

            // Assert.
            movie.ActiveShowtimes.Should()
                          .Contain(showtimeId)
                          .And
                          .HaveCount(1);

            movie.Events.Should()
                              .ContainSingle(x => x is ShowtimeScheduledEvent)
                              .Which.Should().BeOfType<ShowtimeScheduledEvent>()
                              .Which.Should().Match<ShowtimeScheduledEvent>(e =>
                                                                            e.AggregateId == movie.Id &&
                                                                            e.ShowtimeId == showtimeId);
        }

        [Fact]
        public void RemoveActiveShowtimeToMovie_WhenShowtimeIdIsValid_ShouldAddShowtimeIdAndAddActiveShowtimeRemovedEvent()
        {
            // Arrange.
            var movie = CreateMovieUtils.Create();
            var showtimeId = Constants.Showtime.Id;
            movie.ScheduleShowtime(showtimeId);

            // Act.
            movie.CancelShowtime(showtimeId);

            // Assert.
            movie.ActiveShowtimes.Should()
                          .NotContain(showtimeId)
                          .And
                          .HaveCount(0);

            movie.Events.Should()
                              .ContainSingle(x => x is ShowtimeCanceledEvent)
                              .Which.Should().BeOfType<ShowtimeCanceledEvent>()
                              .Which.Should().Match<ShowtimeCanceledEvent>(e =>
                                                                            e.AggregateId == movie.Id &&
                                                                            e.ShowtimeId == showtimeId);
        }

        [Fact]
        public void CancelShowtime_AfterReloadingTheAggregate_ShouldBeANoOp()
        {
            var showtimeId = NewShowtimeId();
            var movie = NewMovieWithShowtime(showtimeId);
            movie.CancelShowtime(showtimeId);

            var reloaded = Reload(movie);

            var act = () => reloaded.CancelShowtime(showtimeId);

            act.Should().NotThrow();
            reloaded.Events.Should().BeEmpty();
        }

        [Fact]
        public void CancelShowtime_WhenTheShowtimeIsNotRegisteredYet_ShouldFailSoTheReactorRetriesIt()
        {
            var movie = NewMovie();

            var act = () => movie.CancelShowtime(NewShowtimeId());

            act.Should().Throw<BusinessRuleValidationException>();
        }

        [Fact]
        public void ScheduleShowtime_WhenAlreadyRegistered_ShouldBeANoOp()
        {
            var showtimeId = NewShowtimeId();
            var movie = NewMovieWithShowtime(showtimeId);

            var reloaded = Reload(movie);

            reloaded.ScheduleShowtime(showtimeId);

            reloaded.Events.Should().BeEmpty();
            reloaded.ActiveShowtimes.Should().ContainSingle();
        }

        [Fact]
        public void ScheduleShowtime_WhenTheShowtimeAlreadyFinished_ShouldNotActivateItAgain()
        {
            var showtimeId = NewShowtimeId();
            var movie = NewMovieWithShowtime(showtimeId);
            movie.CancelShowtime(showtimeId);

            var reloaded = Reload(movie);

            reloaded.ScheduleShowtime(showtimeId);

            reloaded.Events.Should().BeEmpty();
            reloaded.ActiveShowtimes.Should().BeEmpty();
        }

        private static Movie NewMovie()
        {
            var runtime = Runtime.Create(TimeSpan.FromHours(2));

            return Movie.Add(
                new MovieId(Guid.NewGuid()),
                Title.Create("Test movie"),
                runtime,
                ExhibitionPeriod.Create(
                    StartingPeriod.Create(DateTimeOffset.UtcNow.AddDays(1)),
                    EndOfPeriod.Create(DateTimeOffset.UtcNow.AddDays(30)),
                    runtime));
        }

        private static Movie NewMovieWithShowtime(ShowtimeId showtimeId)
        {
            var movie = NewMovie();
            movie.ScheduleShowtime(showtimeId);

            return movie;
        }

        private static ShowtimeId NewShowtimeId()
            => new(Guid.NewGuid());

        private static Movie Reload(Movie source)
        {
            var reloaded = (Movie)Activator.CreateInstance(typeof(Movie), nonPublic: true)!;
            reloaded.Load(source.Events.ToList());

            return reloaded;
        }
    }
}