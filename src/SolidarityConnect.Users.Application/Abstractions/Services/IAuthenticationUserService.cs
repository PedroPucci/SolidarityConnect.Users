using SolidarityConnect.Users.Application.Contracts.Dto;
using SolidarityConnect.Users.Domain.Common;

namespace SolidarityConnect.Users.Application.Abstractions.Services
{
    public interface IAuthenticationUserService
    {
        Task<Result<string>> Login(UserForAuthenticationDTO userEntity);
    }
}