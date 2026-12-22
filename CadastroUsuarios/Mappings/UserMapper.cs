using CadastroUsuarios.DTOs;
using CadastroUsuarios.Entities;

namespace CadastroUsuarios.Mappings
{
    public class UserMapper
    {
        public static UserResponseDto ToResponseDto(Users users)
        {
            var response = new UserResponseDto
            {
                Id = users.Id,
                Name = users.Name,
                Age = users.Age,
                Country = users.Country,
                Email = users.Email

            };
            return response;
        }

        public static Users ToEntity(CreateUserDto dto)
        {
            var response = new Users
            {
                Name = dto.Name,
                Age = dto.Age,
                Country = dto.Country,
                Cpf = dto.Cpf,
                Email = dto.Email
            };
            return response;
        }

        public static Users ToEntity(UpdateUserDto dto)
        {
            var response = new Users
            {
                Name = dto.Name,
                Age = dto.Age,
                Country = dto.Country,
                Cpf = dto.Cpf,
                Email = dto.Email
            };
            return response;
        }
    }
}
