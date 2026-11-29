using SolidarityConnect.Users.Domain.Entities;

namespace SolidarityConnect.Users.Application.Abstractions.Repositories
{
    public interface IUserRepository
    {
        Task<UserEntity> Add(UserEntity userEntity, string password);
        UserEntity Update(UserEntity userEntity);
        Task<bool> Delete(string id);
        Task<List<UserEntity>> Get();
        Task<UserEntity?> GetByIdCheck(string id);
        Task<bool> CheckPassword(UserEntity userEntity, string password);
        Task<UserEntity?> GetByEmail(string email);
    }
}