namespace JordiAragonZaragoza.Cinema.Reservation.Cinema.Application.CommandHandlers.AddCinema
{
    using FluentValidation;
    using JordiAragonZaragoza.Cinema.Reservation.Cinema.Application.Contracts.Commands;

    public sealed class AddCinemaCommandValidator : AbstractValidator<AddCinemaCommand>
    {
        public AddCinemaCommandValidator()
        {
            this.RuleFor(x => x.CinemaId)
              .NotEmpty().WithMessage("CinemaId is required.");
        }
    }
}