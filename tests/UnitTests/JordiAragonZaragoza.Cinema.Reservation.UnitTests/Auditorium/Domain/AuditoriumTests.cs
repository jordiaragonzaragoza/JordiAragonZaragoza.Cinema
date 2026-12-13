namespace JordiAragonZaragoza.Cinema.Reservation.UnitTests.Auditorium.Domain
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using AwesomeAssertions;
    using JordiAragonZaragoza.Cinema.Reservation.Auditorium.Domain;
    using JordiAragonZaragoza.Cinema.Reservation.Auditorium.Domain.Events;
    using JordiAragonZaragoza.Cinema.Reservation.Cinema.Domain;
    using JordiAragonZaragoza.Cinema.Reservation.Showtime.Domain;
    using JordiAragonZaragoza.Cinema.Reservation.TestUtilities.Domain;
    using JordiAragonZaragoza.SharedKernel.Domain.Exceptions;
    using Xunit;

    public sealed class AuditoriumTests
    {
        public static IEnumerable<object[]> InvalidArgumentsCreateAuditorium()
        {
            var id = Constants.Auditorium.Id;
            var cinemaId = Constants.Cinema.Id;
            var name = Constants.Auditorium.Name;
            var rows = Constants.Auditorium.Rows;
            var seatsPerRow = Constants.Auditorium.SeatsPerRow;

            var idValues = new object[] { default!, id };
            var cinemaIdValues = new object[] { default!, cinemaId };
            var nameValues = new object[] { default!, name };
            var rowsValues = new object[] { default!, rows };
            var seatsPerRowValues = new object[] { default!, seatsPerRow };

            foreach (var idValue in idValues)
            {
                foreach (var cinemaIdValue in cinemaIdValues)
                {
                    foreach (var nameValue in nameValues)
                    {
                        foreach (var rowsValue in rowsValues)
                        {
                            foreach (var seatsPerRowValue in seatsPerRowValues)
                            {
                                if (idValue != null && idValue.Equals(id) &&
                                    cinemaIdValue != null && cinemaIdValue.Equals(cinemaId) &&
                                    nameValue != null && nameValue.Equals(name) &&
                                    rowsValue != null && rowsValue.Equals(rows) &&
                                    seatsPerRowValue != null && seatsPerRowValue.Equals(seatsPerRow))
                                {
                                    continue;
                                }

                                yield return new object[] { idValue!, cinemaIdValue!, nameValue!, rowsValue!, seatsPerRowValue! };
                            }
                        }
                    }
                }
            }
        }

        [Fact]
        public void CreateAuditorium_WhenHavingCorrectArguments_ShouldCreateAuditoriumAndAddAuditoriumCreatedEvent()
        {
            // Arrange
            var id = Constants.Auditorium.Id;
            var cinemaId = Constants.Cinema.Id;
            var name = Constants.Auditorium.Name;
            var rows = Constants.Auditorium.Rows;
            var seatsPerRow = Constants.Auditorium.SeatsPerRow;

            // Act
            var auditorium = Auditorium.Create(id, cinemaId, name, rows, seatsPerRow);

            // Assert
            auditorium.Should().NotBeNull();
            auditorium.Id.Should().Be(id);
            auditorium.Rows.Should().Be(rows);
            auditorium.SeatsPerRow.Should().Be(seatsPerRow);
            auditorium.Seats.Should().HaveCount(rows * seatsPerRow);

            auditorium.Events.Should()
                              .ContainSingle(x => x is AuditoriumCreatedEvent)
                              .Which.Should().BeOfType<AuditoriumCreatedEvent>()
                              .Which.Should().Match<AuditoriumCreatedEvent>(e =>
                                                                            e.AggregateId == id &&
                                                                            e.CinemaId == cinemaId &&
                                                                            e.Name == name &&
                                                                            e.Rows == rows &&
                                                                            e.SeatsPerRow == seatsPerRow);
        }

        [Theory]
        [MemberData(nameof(InvalidArgumentsCreateAuditorium))]
        public void CreateAuditorium_WhenHavingInCorrectRowsSeatsArguments_ShouldThrowInvalidAggregateStateException(
            AuditoriumId id,
            CinemaId cinemaId,
            Name name,
            Rows rows,
            SeatsPerRow seatsPerRow)
        {
            // Act
            Func<Auditorium> auditorium = () => Auditorium.Create(id, cinemaId, name, rows, seatsPerRow);

            // Assert
            auditorium.Should().Throw<Exception>();
        }

        [Fact]
        public void RemoveAuditorium_WhenHavingValidArguments_ShouldAddAuditoriumRemovedEvent()
        {
            // Arrange.
            var auditorium = CreateAuditoriumUtils.Create();

            // Act.
            auditorium.Remove();

            auditorium.Events.Should()
                              .ContainSingle(x => x is AuditoriumRemovedEvent)
                              .Which.Should().BeOfType<AuditoriumRemovedEvent>()
                              .Which.Should().Match<AuditoriumRemovedEvent>(e => e.AggregateId == auditorium.Id);
        }

        [Fact]
        public void AddActiveShowtimeToAuditorium_WhenShowtimeIdIsValid_ShouldAddShowtimeIdAndAddActiveShowtimeAddedEvent()
        {
            // Arrange.
            var auditorium = CreateAuditoriumUtils.Create();
            var showtimeId = Constants.Showtime.Id;

            // Act.
            auditorium.ScheduleShowtime(showtimeId);

            // Assert.
            auditorium.ActiveShowtimes.Should()
                          .Contain(showtimeId)
                          .And
                          .HaveCount(1);

            auditorium.Events.Should()
                              .ContainSingle(x => x is ShowtimeScheduledEvent)
                              .Which.Should().BeOfType<ShowtimeScheduledEvent>()
                              .Which.Should().Match<ShowtimeScheduledEvent>(e =>
                                                                            e.AggregateId == auditorium.Id &&
                                                                            e.ShowtimeId == showtimeId);
        }

        [Fact]
        public void AddActiveShowtimeToAuditorium_WhenShowtimeIdIsInvalid_ShouldThrowArgumentNullException()
        {
            // Arrange.
            var auditorium = CreateAuditoriumUtils.Create();
            ShowtimeId showtimeId = null!;

            // Act.
            Action addShowtime = () => auditorium.ScheduleShowtime(showtimeId);

            // Assert.
            addShowtime.Should().Throw<ArgumentNullException>();
        }

        [Fact]
        public void RemoveActiveShowtimeToAuditorium_WhenShowtimeIdIsValid_ShouldAddShowtimeIdAndAddActiveShowtimeRemovedEvent()
        {
            // Arrange.
            var auditorium = CreateAuditoriumUtils.Create();
            var showtimeId = Constants.Showtime.Id;
            auditorium.ScheduleShowtime(showtimeId);

            // Act.
            auditorium.CancelShowtime(showtimeId);

            // Assert.
            auditorium.ActiveShowtimes.Should()
                          .NotContain(showtimeId)
                          .And
                          .HaveCount(0);

            auditorium.Events.Should()
                              .ContainSingle(x => x is ShowtimeCanceledEvent)
                              .Which.Should().BeOfType<ShowtimeCanceledEvent>()
                              .Which.Should().Match<ShowtimeCanceledEvent>(e =>
                                                                            e.AggregateId == auditorium.Id &&
                                                                            e.ShowtimeId == showtimeId);
        }

        [Fact]
        public void RemoveShowtimeToAuditorium_WhenShowtimeIdIsInvalid_ShouldThrowArgumentNullException()
        {
            // Arrange.
            var auditorium = CreateAuditoriumUtils.Create();
            ShowtimeId showtimeId = default!;

            // Act.
            Action removeShowtime = () => auditorium.CancelShowtime(showtimeId);

            // Assert.
            removeShowtime.Should().Throw<ArgumentNullException>();
        }

        [Fact]
        public void RemoveShowtimeToAuditorium_WhenShowtimeIdIsNotPresent_ShouldThrowBusinessRuleValidationException()
        {
            // Arrange
            var auditorium = CreateAuditoriumUtils.Create();
            var showtimeId = Constants.Showtime.Id;

            // Act.
            Action removeShowtime = () => auditorium.CancelShowtime(showtimeId);

            // Assert.
            removeShowtime.Should().Throw<BusinessRuleValidationException>();
        }

        [Fact]
        public void CancelShowtime_WhenRepeatedOnTheSameInstance_ShouldBeANoOp()
        {
            var showtimeId = NewShowtimeId();
            var auditorium = NewAuditoriumWithShowtime(showtimeId);
            auditorium.ClearEvents();

            auditorium.CancelShowtime(showtimeId);
            auditorium.ClearEvents();

            var act = () => auditorium.CancelShowtime(showtimeId);

            act.Should().NotThrow();
            auditorium.Events.Should().BeEmpty();
        }

        [Fact]
        public void CancelShowtime_AfterReloadingTheAggregate_ShouldBeANoOp()
        {
            var showtimeId = NewShowtimeId();
            var auditorium = NewAuditoriumWithShowtime(showtimeId);
            auditorium.CancelShowtime(showtimeId);

            var reloaded = Reload(auditorium);

            var act = () => reloaded.CancelShowtime(showtimeId);

            act.Should().NotThrow();
            reloaded.Events.Should().BeEmpty();
        }

        [Fact]
        public void CancelShowtime_WhenTheShowtimeIsNotRegisteredYet_ShouldFailSoTheReactorRetriesIt()
        {
            var auditorium = NewAuditorium();

            var act = () => auditorium.CancelShowtime(NewShowtimeId());

            act.Should().Throw<BusinessRuleValidationException>();
        }

        [Fact]
        public void EndShowtime_AfterReloadingTheAggregate_ShouldBeANoOp()
        {
            var showtimeId = NewShowtimeId();
            var auditorium = NewAuditoriumWithShowtime(showtimeId);
            auditorium.EndShowtime(showtimeId);

            var reloaded = Reload(auditorium);

            var act = () => reloaded.EndShowtime(showtimeId);

            act.Should().NotThrow();
            reloaded.Events.Should().BeEmpty();
        }

        [Fact]
        public void ScheduleShowtime_WhenAlreadyRegistered_ShouldBeANoOp()
        {
            var showtimeId = NewShowtimeId();
            var auditorium = NewAuditoriumWithShowtime(showtimeId);

            var reloaded = Reload(auditorium);

            var act = () => reloaded.ScheduleShowtime(showtimeId);

            act.Should().NotThrow();
            reloaded.Events.Should().BeEmpty();
            reloaded.ActiveShowtimes.Should().ContainSingle();
        }

        [Fact]
        public void ScheduleShowtime_WhenTheShowtimeAlreadyFinished_ShouldNotActivateItAgain()
        {
            // A late or repeated scheduling command that arrives after the showtime was canceled
            // must not leave a showtime active forever (it would block the removal of the auditorium).
            var showtimeId = NewShowtimeId();
            var auditorium = NewAuditoriumWithShowtime(showtimeId);
            auditorium.CancelShowtime(showtimeId);

            var reloaded = Reload(auditorium);

            reloaded.ScheduleShowtime(showtimeId);

            reloaded.Events.Should().BeEmpty();
            reloaded.ActiveShowtimes.Should().BeEmpty();
        }

        private static Auditorium NewAuditorium()
            => Auditorium.Create(
                new AuditoriumId(Guid.NewGuid()),
                new CinemaId(Guid.NewGuid()),
                Name.Create("Auditorium"),
                Rows.Create(1),
                SeatsPerRow.Create(1));

        private static Auditorium NewAuditoriumWithShowtime(ShowtimeId showtimeId)
        {
            var auditorium = NewAuditorium();
            auditorium.ScheduleShowtime(showtimeId);

            return auditorium;
        }

        private static ShowtimeId NewShowtimeId()
            => new(Guid.NewGuid());

        private static Auditorium Reload(Auditorium source)
        {
            var reloaded = (Auditorium)Activator.CreateInstance(typeof(Auditorium), nonPublic: true)!;
            reloaded.Load(source.Events.ToList());

            return reloaded;
        }
    }
}