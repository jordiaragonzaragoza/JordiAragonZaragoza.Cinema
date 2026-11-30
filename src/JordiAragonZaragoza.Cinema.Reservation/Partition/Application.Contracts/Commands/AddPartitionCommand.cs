namespace JordiAragonZaragoza.Cinema.Reservation.Partition.Application.Contracts.Commands
{
    using System;
    using JordiAragonZaragoza.SharedKernel.Application.Attributes;
    using JordiAragonZaragoza.SharedKernel.Application.Contracts.Interfaces;

    [SystemInitiated]
    public sealed record class AddPartitionCommand(Guid PartitionId) : ICommand;
}