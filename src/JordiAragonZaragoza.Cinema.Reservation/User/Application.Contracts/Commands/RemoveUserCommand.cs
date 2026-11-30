namespace JordiAragonZaragoza.Cinema.Reservation.User.Application.Contracts.Commands
{
    using System;
    using JordiAragonZaragoza.SharedKernel.Application.Attributes;
    using JordiAragonZaragoza.SharedKernel.Application.Contracts.Interfaces;

    /*// Two attributes = AND of roles: Admin AND Compliance (irreversible operation on personal data),
    // plus the permission and the UserNotSelf policy (nobody removes themselves).
    [Authorize(
        Roles = Roles.Admin,
        Permissions = UserPermissions.RemoveUser,
        Policies = Policies.UserNotSelf)]
    [Authorize(Roles = Roles.Compliance)]*/
    [SystemInitiated]
    public sealed record class RemoveUserCommand(Guid UserId) : ICommand, IPolicyResourceRequest
    {
        public Guid ResourceId => this.UserId;
    }
}
