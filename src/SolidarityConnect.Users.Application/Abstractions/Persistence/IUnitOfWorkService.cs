using SolidarityConnect.Users.Application.Services;

namespace SolidarityConnect.Users.Application.Abstractions.Persistence
{
    public interface IUnitOfWorkService
    {
        UserService UserService { get; }
        AuthenticationService AuthenticationService { get; }
    }
}