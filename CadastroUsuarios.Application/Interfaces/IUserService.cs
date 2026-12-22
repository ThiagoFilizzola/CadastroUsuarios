using CadastroUsuarios.Domain.Entities;
namespace CadastroUsuarios.Application.Interfaces
{
    public interface IUserService
    {
        Task<IEnumerable<Users>> GetUsers();
        Task<Users> GetUserById(int id);
        Task<Users> AddUser(Users user);
        Task<Users> UpdateUser(Users user, int id);
        Task<Users> RemoveUser(int id);
    }
}
