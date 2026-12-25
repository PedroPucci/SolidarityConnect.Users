using Microsoft.AspNetCore.Identity;
using SolidarityConnect.Users.Application.Services;
using SolidarityConnect.Users.Domain.Entities;
using FluentValidation;
using SolidarityConnect.Users.Application.Contracts.Dto;

namespace SolidarityConnect.Users.Application.Abstractions.Persistence
{
    public class UnitOfWorkService : IUnitOfWorkService
    {
        private readonly IRepositoryUoW _repositoryUoW;
        private readonly UserManager<UserEntity> _userManager;
        private readonly RoleManager<ProfileEntity> _roleManager;
        private readonly IValidator<CreateUserRequestDto> _userRequestValidator;

        private UserService? userService;
        private AuthenticationService? authenticationService;

        public UnitOfWorkService(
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

        public UserService UserService
        {
            get
            {
                if (userService is null)
                    userService = new UserService(
                        _repositoryUoW,
                        _userManager,
                        _roleManager,
                        _userRequestValidator);

                return userService;
            }
        }

        public AuthenticationService AuthenticationService
        {
            get
            {
                if (authenticationService is null)
                    authenticationService = new AuthenticationService(
                        _repositoryUoW,
                        _userManager);
                return authenticationService;
            }
        }
    }
}