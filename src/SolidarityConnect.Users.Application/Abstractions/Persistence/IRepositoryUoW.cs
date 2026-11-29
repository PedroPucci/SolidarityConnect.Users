using Microsoft.EntityFrameworkCore.Storage;
using SolidarityConnect.Users.Application.Abstractions.Repositories;

namespace SolidarityConnect.Users.Application.Abstractions.Persistence
{
    public interface IRepositoryUoW
    {
        IUserRepository UserRepository { get; }

        Task SaveAsync();
        void Commit();
        IDbContextTransaction BeginTransaction();
    }
}