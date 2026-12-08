namespace JordiAragonZaragoza.Cinema.Reservation.User.Application.Contracts.Commands
{
    using System;
    using JordiAragonZaragoza.SharedKernel.Application.Attributes;
    using JordiAragonZaragoza.SharedKernel.Application.Contracts.Interfaces;

    [SystemInitiated]
    public sealed record class RemoveUserCommand(Guid UserId) : ICommand, IPolicyResourceRequest
    {
        public Guid ResourceId => this.UserId;
    }
}
