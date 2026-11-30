namespace JordiAragonZaragoza.Cinema.Reservation.Tenant.Application.CommandHandlers.AddTenant
{
    using FluentValidation;
    using JordiAragonZaragoza.Cinema.Reservation.Tenant.Application.Contracts.Commands;

    public sealed class AddTenantCommandValidator : AbstractValidator<AddTenantCommand>
    {
        public AddTenantCommandValidator()
        {
            this.RuleFor(x => x.TenantId)
              .NotEmpty().WithMessage("TenantId is required.");
        }
    }
}