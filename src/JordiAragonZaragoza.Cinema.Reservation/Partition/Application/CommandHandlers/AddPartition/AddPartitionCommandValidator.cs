namespace JordiAragonZaragoza.Cinema.Reservation.Partition.Application.CommandHandlers.AddPartition
{
    using FluentValidation;
    using JordiAragonZaragoza.Cinema.Reservation.Partition.Application.Contracts.Commands;

    public sealed class AddPartitionCommandValidator : AbstractValidator<AddPartitionCommand>
    {
        public AddPartitionCommandValidator()
        {
            this.RuleFor(x => x.PartitionId)
              .NotEmpty().WithMessage("PartitionId is required.");
        }
    }
}