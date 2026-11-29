using SolidarityConnect.Users.Application.Contracts.Dto;
using SolidarityConnect.Users.Domain.Common;
using SolidarityConnect.Users.Domain.Entities;

namespace SolidarityConnect.Users.Application.Abstractions.Services
{
    public interface IUserService
    {
        Task<Result<UserEntity>> Add(CreateUserRequestDto createUserRequestDto);
        Task<Result<bool>> Update(string id, UpdateUserRequestDto updateUserRequestDto);
        Task<Result<bool>> Delete(string id);
        Task<List<UserEntity>> Get();
        Task<Result<UserResponseDto>> GetById(string id);
    }
}