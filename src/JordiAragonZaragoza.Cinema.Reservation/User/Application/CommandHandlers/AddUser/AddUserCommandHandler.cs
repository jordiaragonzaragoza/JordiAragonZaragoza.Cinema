namespace JordiAragonZaragoza.Cinema.Reservation.User.Application.CommandHandlers.AddUser
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Ardalis.Result;
    using JordiAragonZaragoza.Cinema.Reservation.User.Application.Contracts.Commands;
    using JordiAragonZaragoza.Cinema.Reservation.User.Domain;
    using JordiAragonZaragoza.SharedKernel.Application.Contracts.Interfaces;
    using JordiAragonZaragoza.SharedKernel.Contracts.Repositories;

    public sealed class AddUserCommandHandler : ICommandHandler<AddUserCommand>
    {
        private readonly IRepository<User, UserId> userRepository;

        public AddUserCommandHandler(IRepository<User, UserId> userRepository)
        {
            this.userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
        }

        public async Task<Result> Handle(AddUserCommand request, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request, nameof(request));

            var newUser = User.Create(
                id: new UserId(request.UserId));

            await this.userRepository.AddAsync(newUser, cancellationToken);

            return Result.NoContent();
        }
    }
}