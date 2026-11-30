namespace JordiAragonZaragoza.Cinema.Reservation.UnitTests.User.Application.Commands.AddUser
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using AwesomeAssertions;
    using JordiAragonZaragoza.Cinema.Reservation.TestUtilities.Application;
    using JordiAragonZaragoza.Cinema.Reservation.User.Application.CommandHandlers.AddUser;
    using JordiAragonZaragoza.Cinema.Reservation.User.Domain;
    using JordiAragonZaragoza.SharedKernel.Contracts.Repositories;
    using NSubstitute;
    using Xunit;

    public sealed class AddUserCommandHandlerTests
    {
        private readonly AddUserCommandHandler handler;
        private readonly IRepository<User, UserId> mockUserRepository;

        public AddUserCommandHandlerTests()
        {
            this.mockUserRepository = Substitute.For<IRepository<User, UserId>>();
            this.handler = new AddUserCommandHandler(this.mockUserRepository);
        }

        public static IEnumerable<object[]> InvalidArgumentsAddUserCommandHandler()
        {
            yield return new object[] { default! };
        }

        [Theory]
        [MemberData(nameof(InvalidArgumentsAddUserCommandHandler))]
        public void AddUserCommandHandler_WhenHavingInvalidArguments_ShouldThrowArgumentNullException(
            IRepository<User, UserId> userRepository)
        {
            FluentActions.Invoking(() => new AddUserCommandHandler(userRepository))
                .Should().Throw<ArgumentNullException>();
        }

        [Fact]
        public async Task HandleAddUserCommand_WhenCommandIsValid_ShouldCreateAndReturnSuccess()
        {
            // Arrange.
            var addUserCommand = UserCommandUtils.CreateAddUserCommand();

            // Act.
            var result = await this.handler.Handle(addUserCommand, default);

            // Assert.
            result.IsSuccess.Should().BeTrue();
            result.Should().NotBeNull();
            await this.mockUserRepository.Received(1).AddAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
        }
    }
}