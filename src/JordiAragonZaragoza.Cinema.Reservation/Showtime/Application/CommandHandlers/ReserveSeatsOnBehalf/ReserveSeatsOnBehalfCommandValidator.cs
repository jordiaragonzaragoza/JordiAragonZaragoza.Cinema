namespace JordiAragonZaragoza.Cinema.Reservation.Showtime.Application.CommandHandlers.ReserveSeatsOnBehalf
{
    using FluentValidation;
    using JordiAragonZaragoza.Cinema.Reservation.Showtime.Application.Contracts.Commands;

    public sealed class ReserveSeatsOnBehalfCommandValidator : AbstractValidator<ReserveSeatsOnBehalfCommand>
    {
        public ReserveSeatsOnBehalfCommandValidator()
        {
            this.RuleFor(x => x.ReservationId)
                .NotEmpty().WithMessage("ReservationId is required.");

            this.RuleFor(x => x.ShowtimeId)
                .NotEmpty().WithMessage("ShowtimeId is required.");

            this.RuleFor(x => x.SeatsIds)
                .NotEmpty().WithMessage("SeatsIds is required.");

            this.RuleFor(x => x.CustomerId)
                .NotEmpty().WithMessage("CustomerId is required.");
        }
    }
}