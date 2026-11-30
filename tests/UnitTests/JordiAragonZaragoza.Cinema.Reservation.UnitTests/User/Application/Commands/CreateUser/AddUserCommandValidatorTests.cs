namespace JordiAragonZaragoza.Cinema.Reservation.UnitTests.User.Application.Commands.AddUser
{
    using System;
    using AwesomeAssertions;
    using JordiAragonZaragoza.Cinema.Reservation.TestUtilities.Application;
    using JordiAragonZaragoza.Cinema.Reservation.User.Application.CommandHandlers.AddUser;
    using JordiAragonZaragoza.Cinema.Reservation.User.Application.Contracts.Commands;
    using Xunit;

    public sealed class AddUserCommandValidatorTests
    {
        private readonly AddUserCommandValidator validator;

        public AddUserCommandValidatorTests()
        {
            this.validator = new AddUserCommandValidator();
        }

        [Fact]
        public void ValidateAddUserCommand_WhenCommandIsValid_ShouldNotHaveError()
        {
            // Arrange.
            var addUserCommand = UserCommandUtils.CreateAddUserCommand();

            // Act.
            var validationResult = this.validator.Validate(addUserCommand);

            // Assert.
            validationResult.IsValid.Should().BeTrue();
            validationResult.Errors.Should().BeEmpty();
        }

        [Fact]
        public void ValidateAddUserCommand_WhenUserIdIsEmpty_ShouldHaveAnError()
        {
            // Arrange.
            var addUserCommand = new AddUserCommand(Guid.Empty);

            // Act.
            var validationResult = this.validator.Validate(addUserCommand);

            // Assert.
            validationResult.IsValid.Should().BeFalse();
            validationResult.Errors.Should().ContainSingle();
            validationResult.Errors.Should().ContainSingle(error => error.ErrorMessage == "UserId is required.");
        }
    }
}