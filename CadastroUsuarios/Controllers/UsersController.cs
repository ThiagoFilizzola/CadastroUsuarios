using CadastroUsuarios.DTOs;
using CadastroUsuarios.Entities;
using CadastroUsuarios.Mappings;
using CadastroUsuarios.Services;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using CadastroUsuarios.Application.Interfaces;

namespace CadastroUsuarios.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UsersController : ControllerBase
    {
        private readonly IUserService _userService;

        public UsersController(IUserService userService)
        {
            _userService = userService;
        }

        [HttpGet (Name = "GetUsers")]

        public async Task<ActionResult<IEnumerable<UserResponseDto>>> GetUsers()
        {
            var user = await _userService.GetUsers();

            var userDto = user.Select(user => UserMapper.ToResponseDto(user));
            return Ok(userDto);

        }

        [HttpGet("{id:int}", Name = "GetUsersById")]

        public async Task<ActionResult<UserResponseDto>> GetUsersById(int id)
        {
            var user = await _userService.GetUserById(id);

            if (user is null)
            {
                return NotFound();
            }

            var userDto = UserMapper.ToResponseDto(user);

            return Ok(userDto);

        }

        [HttpPost]

        public async Task<ActionResult<UserResponseDto>> CreateUser([FromBody] CreateUserDto userDto)
        {
            var user = UserMapper.ToEntity(userDto);
            var addUser = await _userService.AddUser(user);

            var userDtoResponse = UserMapper.ToResponseDto(addUser);

            return new CreatedAtRouteResult("GetUsersById", new { id = userDtoResponse.Id }, userDtoResponse);
        }

        [HttpPut("{id:int}")]

        public async Task<ActionResult<Users>> UpdateUser([FromBody] UpdateUserDto userDto, int id)
        {
            var user = UserMapper.ToEntity(userDto);

            var userUp =  await _userService.UpdateUser(user, id);

            if (userUp is null)
            {
                return NotFound();
            }

            return NoContent();
        }

        [HttpDelete("{id:int}")]

        public async Task<ActionResult<Users>> DeleteUser(int id)
        {
            var user = await _userService.RemoveUser(id);

            if (user is null)
            {
                return NotFound();
            }

            return NoContent();

        }

        [HttpGet("test-error")]
        public IActionResult TestError()
        {
            throw new Exception("Erro proposital para teste");
        }
    }
}
