using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore.Storage;
using Moq;
using SolidarityConnect.Users.Application.Abstractions.Persistence;
using SolidarityConnect.Users.Application.Contracts.Dto;
using SolidarityConnect.Users.Application.Services;
using SolidarityConnect.Users.Domain.Entities;
using SolidarityConnect.Users.Shared.Logging;

namespace SolidarityConnect.Users.Tests.Services
{
    public class UserServiceTests
    {
        private readonly Mock<IRepositoryUoW> _repositoryUoWMock;
        private readonly Mock<UserManager<UserEntity>> _userManagerMock;
        private readonly Mock<RoleManager<ProfileEntity>> _roleManagerMock;
        private readonly Mock<IValidator<CreateUserRequestDto>> _userRequestValidatorMock;
        private readonly Mock<IDbContextTransaction> _transactionMock;

        private readonly UserService _userService;

        public UserServiceTests()
        {
            _repositoryUoWMock = new Mock<IRepositoryUoW>();
            _transactionMock = new Mock<IDbContextTransaction>();

            _userRequestValidatorMock =
                new Mock<IValidator<CreateUserRequestDto>>();

            _userManagerMock = new Mock<UserManager<UserEntity>>(
                Mock.Of<IUserStore<UserEntity>>(),
                null, null, null, null, null, null, null, null);

            _roleManagerMock = new Mock<RoleManager<ProfileEntity>>(
                Mock.Of<IRoleStore<ProfileEntity>>(),
                null, null, null, null);

            _repositoryUoWMock
                .Setup(x => x.BeginTransaction())
                .Returns(_transactionMock.Object);

            _userRequestValidatorMock
                .Setup(x => x.ValidateAsync(
                    It.IsAny<CreateUserRequestDto>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ValidationResult());

            _roleManagerMock
                .Setup(x => x.RoleExistsAsync(It.IsAny<string>()))
                .ReturnsAsync(true);

            _userManagerMock
                .Setup(x => x.CreateAsync(
                    It.IsAny<UserEntity>(),
                    It.IsAny<string>()))
                .ReturnsAsync(IdentityResult.Success);

            _userManagerMock
                .Setup(x => x.AddToRoleAsync(
                    It.IsAny<UserEntity>(),
                    It.IsAny<string>()))
                .ReturnsAsync(IdentityResult.Success);

            _transactionMock
                .Setup(x => x.CommitAsync(It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            _transactionMock
                .Setup(x => x.RollbackAsync(It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            _userService = new UserService(
                _repositoryUoWMock.Object,
                _userManagerMock.Object,
                _roleManagerMock.Object,
                _userRequestValidatorMock.Object);
        }

        [Fact]
        public async Task Add_ShouldReturnSuccess_WhenUserIsValid()
        {
            // Arrange
            var request = CreateValidRequest();
            var beforeCreation = DateTime.UtcNow;

            // Act
            var result = await _userService.Add(request);

            // Assert
            Assert.True(result.Success);
            Assert.NotNull(result.Data);
            Assert.Equal(request.Email, result.Data.Email);
            Assert.Equal(request.Name, result.Data.Name);
            Assert.Equal(request.Email, result.Data.UserName);

            Assert.NotNull(result.Data.CreateDate);
            Assert.InRange(result.Data.CreateDate.Value, beforeCreation, DateTime.UtcNow);
            Assert.Null(result.Data.ModificationDate);

            _userManagerMock.Verify(x => x.CreateAsync(
                It.IsAny<UserEntity>(),
                request.Password!), Times.Once);

            _userManagerMock.Verify(x => x.AddToRoleAsync(
                It.IsAny<UserEntity>(),
                request.Role!), Times.Once);

            _transactionMock.Verify(x => x.CommitAsync(
                It.IsAny<CancellationToken>()), Times.Once);

            _transactionMock.Verify(x => x.RollbackAsync(
                It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task Add_ShouldReturnError_WhenRequestIsInvalid()
        {
            // Arrange
            var request = CreateValidRequest();
            request.Email = "";

            var validationResult = new ValidationResult(
                new[]
                {
                    new ValidationFailure("Email", "Email is required.")
                });

            _userRequestValidatorMock
                .Setup(x => x.ValidateAsync(
                    It.IsAny<CreateUserRequestDto>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(validationResult);

            // Act
            var result = await _userService.Add(request);

            // Assert
            Assert.False(result.Success);
            Assert.Equal("Email is required.", result.Message);

            _repositoryUoWMock.Verify(
                x => x.BeginTransaction(), Times.Never);

            _userManagerMock.Verify(x => x.CreateAsync(
                It.IsAny<UserEntity>(),
                It.IsAny<string>()), Times.Never);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task Add_ShouldReturnError_WhenRoleIsInvalid(string? role)
        {
            // Arrange
            var request = CreateValidRequest();
            request.Role = role;

            // Act
            var result = await _userService.Add(request);

            // Assert
            Assert.False(result.Success);
            Assert.Equal(LogMessages.InvalidRole(), result.Message);

            _roleManagerMock.Verify(x => x.RoleExistsAsync(
                It.IsAny<string>()), Times.Never);

            _repositoryUoWMock.Verify(
                x => x.BeginTransaction(), Times.Never);
        }

        [Fact]
        public async Task Add_ShouldReturnError_WhenRoleDoesNotExist()
        {
            // Arrange
            var request = CreateValidRequest();
            request.Role = "InvalidRole";

            _roleManagerMock
                .Setup(x => x.RoleExistsAsync(request.Role))
                .ReturnsAsync(false);

            // Act
            var result = await _userService.Add(request);

            // Assert
            Assert.False(result.Success);
            Assert.Equal(LogMessages.InvalidCorrectRoles(), result.Message);

            _repositoryUoWMock.Verify(
                x => x.BeginTransaction(), Times.Never);

            _userManagerMock.Verify(x => x.CreateAsync(
                It.IsAny<UserEntity>(),
                It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task Add_ShouldRollback_WhenUserCreationFails()
        {
            // Arrange
            var request = CreateValidRequest();

            var identityResult = IdentityResult.Failed(
                new IdentityError
                {
                    Code = "DuplicateEmail",
                    Description = "Email already exists."
                });

            _userManagerMock
                .Setup(x => x.CreateAsync(
                    It.IsAny<UserEntity>(),
                    It.IsAny<string>()))
                .ReturnsAsync(identityResult);

            // Act
            var result = await _userService.Add(request);

            // Assert
            Assert.False(result.Success);
            Assert.Equal("Email already exists.", result.Message);

            _transactionMock.Verify(x => x.RollbackAsync(
                It.IsAny<CancellationToken>()), Times.Once);

            _transactionMock.Verify(x => x.CommitAsync(
                It.IsAny<CancellationToken>()), Times.Never);

            _userManagerMock.Verify(x => x.AddToRoleAsync(
                It.IsAny<UserEntity>(),
                It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task Add_ShouldRollback_WhenRoleAssignmentFails()
        {
            // Arrange
            var request = CreateValidRequest();

            var identityResult = IdentityResult.Failed(
                new IdentityError
                {
                    Code = "RoleAssignmentFailed",
                    Description = "Failed to assign role."
                });

            _userManagerMock
                .Setup(x => x.AddToRoleAsync(
                    It.IsAny<UserEntity>(),
                    It.IsAny<string>()))
                .ReturnsAsync(identityResult);

            // Act
            var result = await _userService.Add(request);

            // Assert
            Assert.False(result.Success);
            Assert.Equal("Failed to assign role.", result.Message);

            _transactionMock.Verify(x => x.RollbackAsync(
                It.IsAny<CancellationToken>()), Times.Once);

            _transactionMock.Verify(x => x.CommitAsync(
                It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task Add_ShouldRollbackAndThrow_WhenExceptionOccurs()
        {
            // Arrange
            var request = CreateValidRequest();

            _userManagerMock
                .Setup(x => x.CreateAsync(
                    It.IsAny<UserEntity>(),
                    It.IsAny<string>()))
                .ThrowsAsync(new InvalidOperationException(
                    "Unexpected error."));

            // Act
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(
                () => _userService.Add(request));

            // Assert
            Assert.Equal("Unexpected error.", exception.Message);

            _transactionMock.Verify(x => x.RollbackAsync(
                It.IsAny<CancellationToken>()), Times.Once);

            _transactionMock.Verify(x => x.CommitAsync(
                It.IsAny<CancellationToken>()), Times.Never);
        }

        [Theory]
        [InlineData(" Doador ", "Doador")]
        [InlineData(" GestorONG ", "GestorONG")]
        public async Task Add_ShouldTrimRole_WhenRoleContainsSpaces(
            string role,
            string expectedRole)
        {
            // Arrange
            var request = CreateValidRequest();
            request.Role = role;

            // Act
            var result = await _userService.Add(request);

            // Assert
            Assert.True(result.Success);

            _roleManagerMock.Verify(x => x.RoleExistsAsync(
                expectedRole), Times.Once);

            _userManagerMock.Verify(x => x.AddToRoleAsync(
                It.IsAny<UserEntity>(),
                expectedRole), Times.Once);

            _transactionMock.Verify(x => x.CommitAsync(
                It.IsAny<CancellationToken>()), Times.Once);
        }

        private static CreateUserRequestDto CreateValidRequest()
        {
            return new CreateUserRequestDto
            {
                Name = "Pedro Silva",
                Email = "pedro@example.com",
                Password = "Password@123",
                Role = "Doador"
            };
        }
    }
}