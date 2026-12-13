namespace JordiAragonZaragoza.Cinema.Reservation.Movie.Domain
{
    using System;
    using System.Collections.Generic;
    using JordiAragonZaragoza.Cinema.Reservation.Movie.Domain.Events;
    using JordiAragonZaragoza.Cinema.Reservation.Movie.Domain.Rules;
    using JordiAragonZaragoza.Cinema.Reservation.Showtime.Domain;
    using JordiAragonZaragoza.SharedKernel.Domain.Contracts.Interfaces;
    using JordiAragonZaragoza.SharedKernel.Domain.Entities;
    using JordiAragonZaragoza.SharedKernel.Domain.Exceptions;

    using NotFoundException = JordiAragonZaragoza.SharedKernel.Domain.Exceptions.NotFoundException;

    public sealed class Movie : BaseEventSourcedAggregateRoot<MovieId, Guid>
    {
        private readonly List<ShowtimeId> activeShowtimes = new();

        // Showtimes that were active and are not anymore (canceled or ended). The commands of this aggregate are
        // dispatched by reactors, whose events are delivered at least once and without order between competing
        // consumers: knowing that a showtime is already finished is what makes a repeated or late command a no-op.
        private readonly List<ShowtimeId> finishedShowtimes = new();

        // Required by EF.
        private Movie()
        {
        }

        // TODO: It will be removed on view model composition implementation.
        // It belongs to the catalog bounded context but title is inmutable.
        public Title Title { get; private set; } = default!;

        public Runtime Runtime { get; private set; } = default!;

        public ExhibitionPeriod ExhibitionPeriod { get; private set; } = default!;

        public IEnumerable<ShowtimeId> ActiveShowtimes => this.activeShowtimes.AsReadOnly();

        public static Movie Add(
            MovieId id,
            Title title,
            Runtime runtime,
            ExhibitionPeriod exhibitionPeriod)
        {
            ArgumentNullException.ThrowIfNull(id, nameof(id));
            ArgumentNullException.ThrowIfNull(title, nameof(title));
            ArgumentNullException.ThrowIfNull(runtime, nameof(runtime));
            ArgumentNullException.ThrowIfNull(exhibitionPeriod, nameof(exhibitionPeriod));

            var movie = new Movie();

            movie.Apply(new MovieAddedEvent(id, title, runtime, exhibitionPeriod.StartingPeriodOnUtc, exhibitionPeriod.EndOfPeriodOnUtc));

            return movie;
        }

        public void Remove()
        {
            // An Movie cannot be deleted if it has active showtimes.
            // Removing a movie is only possible when the system has reached a consistent state with respect to its showtimes.
            CheckRule(new OnlyMoviesWithoutActiveShowtimesCanBeRemovedRule(this.activeShowtimes.AsReadOnly()));

            this.Apply(new MovieRemovedEvent(this.Id));
        }

        // Idempotent. Called by the ScheduleShowtimeIn... policy, whose event is delivered at least once and
        // without order: a repeated command, or a late one for a showtime that has already finished,
        // must not register it again (it would stay active forever and block the removal).
        public void ScheduleShowtime(ShowtimeId showtimeId)
        {
            ArgumentNullException.ThrowIfNull(showtimeId, nameof(showtimeId));

            if (this.IsActive(showtimeId) || this.HasFinished(showtimeId))
            {
                // Already registered or already finished, no-op.
                return;
            }

            this.Apply(new ShowtimeScheduledEvent(this.Id, showtimeId));
        }

        // Idempotent. Called by the CancelShowtimeIn... policy. Already finished is a no-op; not registered yet is a
        // broken rule (the command overtook the one that registers the showtime) and the reactor retries it.
        public void CancelShowtime(ShowtimeId showtimeId)
        {
            ArgumentNullException.ThrowIfNull(showtimeId, nameof(showtimeId));

            if (this.HasFinished(showtimeId))
            {
                // Already finished, no-op.
                return;
            }

            // Continue using ShowtimeHasToBeAlreadyRegisteredRule, because it is a transient failure and the reactor retries it.
            CheckRule(new ShowtimeHasToBeAlreadyRegisteredRule(this.activeShowtimes.AsReadOnly(), showtimeId));

            this.Apply(new ShowtimeCanceledEvent(this.Id, showtimeId));
        }

        // Idempotent. Called by the EndShowtimeIn... policy, with the same semantics as CancelShowtime.
        public void EndShowtime(ShowtimeId showtimeId)
        {
            ArgumentNullException.ThrowIfNull(showtimeId, nameof(showtimeId));

            if (this.HasFinished(showtimeId))
            {
                // Already finished, no-op.
                return;
            }

            // Continue using ShowtimeHasToBeAlreadyRegisteredRule, because it is a transient failure and the reactor retries it.
            CheckRule(new ShowtimeHasToBeAlreadyRegisteredRule(this.activeShowtimes.AsReadOnly(), showtimeId));

            this.Apply(new ShowtimeEndedEvent(this.Id, showtimeId));
        }

        protected override void When(IDomainEvent domainEvent)
        {
            switch (domainEvent)
            {
                case MovieAddedEvent @event:
                    this.Applier(@event);
                    break;

                case MovieRemovedEvent:
                    break;

                case ShowtimeScheduledEvent @event:
                    this.activeShowtimes.Add(new ShowtimeId(@event.ShowtimeId));
                    break;

                case ShowtimeCanceledEvent @event:
                    this.Finish(new ShowtimeId(@event.ShowtimeId));
                    break;

                case ShowtimeEndedEvent @event:
                    this.Finish(new ShowtimeId(@event.ShowtimeId));
                    break;

                default:
                    throw new EventCannotBeAppliedToAggregateException<Movie, MovieId>(this, domainEvent);
            }
        }

        protected override void EnsureValidState()
        {
            // Not required validation post apply events. This is a deterministic aggregate.
            // All the validations are done on public methods.
        }

        private bool IsActive(ShowtimeId showtimeId)
            => this.activeShowtimes.Contains(showtimeId);

        private bool HasFinished(ShowtimeId showtimeId)
            => this.finishedShowtimes.Contains(showtimeId);

        private void Finish(ShowtimeId showtimeId)
        {
            _ = this.activeShowtimes.Remove(showtimeId);

            if (!this.finishedShowtimes.Contains(showtimeId))
            {
                this.finishedShowtimes.Add(showtimeId);
            }
        }

        private void Applier(MovieAddedEvent @event)
        {
            this.Id = new MovieId(@event.AggregateId);
            this.Title = new Title(@event.Title);
            this.Runtime = new Runtime(@event.Runtime);
            this.ExhibitionPeriod = new ExhibitionPeriod(
                new StartingPeriod(@event.StartingExhibitionPeriodOnUtc),
                new EndOfPeriod(@event.EndOfExhibitionPeriodOnUtc));
        }
    }
}
