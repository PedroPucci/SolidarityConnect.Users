using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore.Storage;
using Serilog;
using SolidarityConnect.Users.Application.Abstractions.Persistence;
using SolidarityConnect.Users.Application.Abstractions.Services;
using SolidarityConnect.Users.Application.Contracts.Dto;
using FluentValidation;
using SolidarityConnect.Users.Domain.Common;
using SolidarityConnect.Users.Domain.Entities;
using SolidarityConnect.Users.Shared.Logging;

namespace SolidarityConnect.Users.Application.Services
{
    public class UserService : IUserService
    {
        private readonly IRepositoryUoW _repositoryUoW;
        private readonly UserManager<UserEntity> _userManager;
        private readonly RoleManager<ProfileEntity> _roleManager;
        private readonly IValidator<CreateUserRequestDto> _userRequestValidator;

        public UserService(
            IRepositoryUoW repositoryUoW,
            UserManager<UserEntity> userManager,
            RoleManager<ProfileEntity> roleManager,
            IValidator<CreateUserRequestDto> userRequestValidator)
        {
            _repositoryUoW = repositoryUoW;
            _userManager = userManager;
            _roleManager = roleManager;
            _userRequestValidator = userRequestValidator;
        }

        public async Task<Result<UserEntity>> Add(CreateUserRequestDto createUserRequestDto)
        {
            var validationResult = await IsValidUserRequest(createUserRequestDto);
            if (!validationResult.Success)
                return Result<UserEntity>.Error(validationResult.Message);

            var roleValidationResult = await IsValidRole(createUserRequestDto.Role);
            if (!roleValidationResult.Success)
                return Result<UserEntity>.Error(roleValidationResult.Message);

            var role = createUserRequestDto.Role!.Trim();
            var userEntity = CreateUserEntity(createUserRequestDto);
            using var transaction = _repositoryUoW.BeginTransaction();

            try
            {
                var createResult = await _userManager.CreateAsync(userEntity, createUserRequestDto.Password!);
                if (!createResult.Succeeded)
                    return await HandleIdentityError(createResult, transaction);

                var roleResult = await _userManager.AddToRoleAsync(userEntity, role);
                if (!roleResult.Succeeded)
                    return await HandleIdentityError(roleResult, transaction);

                await transaction.CommitAsync();
                Log.Information(LogMessages.AddUserSuccess(userEntity));
                return Result<UserEntity>.Ok(userEntity);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                Log.Error(LogMessages.AddUserError(ex));
                throw;
            }
        }

        public async Task<Result<bool>> Delete(string id)
        {
            using var transaction = _repositoryUoW.BeginTransaction();

            try
            {
                var user = await _repositoryUoW.UserRepository.GetByIdCheck(id);

                if (user is null)
                {
                    transaction.Rollback();

                    var message = LogMessages.CannotPerformActionOnUser("retrieve", id);
                    Log.Error(message);

                    return Result<bool>.Error(message);
                }

                user.IsActive = false;
                user.ModificationDate = DateTime.UtcNow;

                _repositoryUoW.UserRepository.Update(user);
                await _repositoryUoW.SaveAsync();
                await transaction.CommitAsync();

                Log.Information(LogMessages.DeleteUserSuccess(user));
                return Result<bool>.Ok();
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                Log.Error(LogMessages.DeleteUserError(ex));
                throw new InvalidOperationException($"Failed to delete user with id {id}. See logs for details.", ex);
            }
        }

        public async Task<List<UserEntity>> Get()
        {
            using var transaction = _repositoryUoW.BeginTransaction();

            try
            {
                List<UserEntity> userEntities = await _repositoryUoW.UserRepository.Get();
                _repositoryUoW.Commit();

                Log.Information(LogMessages.GetAllUsersSuccess());
                return userEntities;
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                Log.Error(LogMessages.GetAllUsersError(ex));
                throw new InvalidOperationException("Error to loading the list User. See logs for details.", ex);
            }
        }

        public async Task<Result<UserResponseDto>> GetById(string id)
        {
            using var transaction = _repositoryUoW.BeginTransaction();

            try
            {
                var user = await _repositoryUoW.UserRepository.GetByIdCheck(id);

                if (user is null)
                {
                    transaction.Rollback();

                    var message = LogMessages.CannotPerformActionOnUser("retrieve", id);
                    Log.Error(message);

                    return Result<UserResponseDto>.Error(message);
                }
                var userResponse = new UserResponseDto
                {
                    Email = user.Email,
                    Name = user.Name,
                    IsActive = user.IsActive
                };

                _repositoryUoW.Commit();

                Log.Information(LogMessages.GetUserByIdSuccess(user));
                return Result<UserResponseDto>.Ok(userResponse);
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                Log.Error(LogMessages.GetUserByIdError(ex));
                throw new InvalidOperationException("Error retrieving the user. See inner exception for details.", ex);
            }
        }

        public async Task<Result<bool>> Update(string id, UpdateUserRequestDto updateUserRequestDto)
        {
            using var transaction = _repositoryUoW.BeginTransaction();

            try
            {
                var user = await _repositoryUoW.UserRepository.GetByIdCheck(id);

                if (user is null)
                {
                    var message = LogMessages.CannotPerformActionOnUser("update", id);
                    Log.Error(message);
                    return Result<bool>.Error(message);
                }

                user.Email = updateUserRequestDto.Email;
                user.Name = updateUserRequestDto.Name;
                user.IsActive = updateUserRequestDto.IsActive;
                user.ModificationDate = DateTime.UtcNow;

                _repositoryUoW.UserRepository.Update(user);
                await _repositoryUoW.SaveAsync();
                await transaction.CommitAsync();

                Log.Information(LogMessages.UpdateUserSuccess(user));
                return Result<bool>.Ok(true);
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                Log.Error(LogMessages.UpdateUserError(ex));
                throw new InvalidOperationException($"Failed to update user with id. See logs for details.", ex);
            }
        }

        private async Task<Result<CreateUserRequestDto>> IsValidUserRequest(CreateUserRequestDto createUserRequestDto)
        {
            var requestValidator = await _userRequestValidator.ValidateAsync(createUserRequestDto);

            if (!requestValidator.IsValid)
            {
                string errorMessage = string.Join(" ", requestValidator.Errors.Select(e => e.ErrorMessage));
                errorMessage = errorMessage.Replace(Environment.NewLine, "");
                Log.Information(errorMessage);
                return Result<CreateUserRequestDto>.Error(errorMessage);
            }

            return Result<CreateUserRequestDto>.Ok();
        }

        private async Task<Result<string>> IsValidRole(string? role)
        {
            if (string.IsNullOrWhiteSpace(role))
            {
                Log.Information(LogMessages.InvalidRole());
                return Result<string>.Error(LogMessages.InvalidRole());
            }

            role = role.Trim();
            var roleExists = await _roleManager.RoleExistsAsync(role);

            if (!roleExists)
            {
                Log.Information(LogMessages.InvalidCorrectRoles());
                return Result<string>.Error(LogMessages.InvalidCorrectRoles());
            }

            return Result<string>.Ok(role);
        }

        private async Task<Result<UserEntity>> HandleIdentityError(IdentityResult identityResult, IDbContextTransaction transaction)
        {
            var errors = string.Join(" ", identityResult.Errors.Select(error => error.Description));
            await transaction.RollbackAsync();
            Log.Information(errors);
            return Result<UserEntity>.Error(errors);
        }

        private static UserEntity CreateUserEntity(CreateUserRequestDto createUserRequestDto)
        {
            return new UserEntity
            {
                Email = createUserRequestDto.Email,
                Name = createUserRequestDto.Name,
                UserName = createUserRequestDto.Email,
                CreateDate = DateTime.UtcNow,
                IsActive = true
            };
        }
    }
}