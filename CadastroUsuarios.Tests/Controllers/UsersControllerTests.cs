using CadastroUsuarios.Controllers;
using CadastroUsuarios.DTOs;
using CadastroUsuarios.Entities;
using CadastroUsuarios.Mappings;
using CadastroUsuarios.Services;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Moq;
using System;
using System.Collections.Generic;
using System.Text;
using Xunit;
namespace CadastroUsuarios.Tests.Controllers
{
    public class UsersControllerTests
    {
        [Fact]
        public async Task GetUserById_ReturnsNotFound_WhenUserDoesNotExists()
        {
            var mockService = new Mock<IUserService>();

            mockService
                .Setup(service => service.GetUserById(10))
                .ReturnsAsync((Users)null);

            var controller = new UsersController(mockService.Object);

            var result = await controller.GetUsersById(10);

            Assert.IsType<NotFoundResult>(result.Result);

            mockService.Verify(
            service => service.GetUserById(10),
            Times.Once
                      );
        }

        [Fact]
        public async Task GetUserById_ReturnsOk_WhenUserExists()
        {
            var mockservice = new Mock<IUserService>();

            var user = new Users
            {
                Id = 1,
                Name = "Thiago",
                Age = 25,
                Country = "Brasil",
                Cpf = "12345678901"
            };

            mockservice
                .Setup(service => service.GetUserById(1))
                .ReturnsAsync(user);

            var controller = new UsersController(mockservice.Object);

            var result = await controller.GetUsersById(1);

            var okResult = Assert.IsType<OkObjectResult>(result.Result);

            var response = Assert.IsType<UserResponseDto>(okResult.Value);

            Assert.Equal(1, response.Id);
            Assert.Equal("Thiago", response.Name);

            

            mockservice.Verify(service => service.GetUserById(1), Times.Once);
        }

        [Fact]
        public async Task CreateUser_ReturnsCreated_WhenUserIsCreated()
        {
            var mockservice = new Mock<IUserService>();

            var user = new Users
            {
                Id = 1,
                Name = "Thiago",
                Age = 25,
                Country = "Brasil",
                Cpf = "12345678901"
            };

            var userDto = new CreateUserDto
            {
                Name = "Thiago",
                Age = 25,
                Country = "Brasil",
                Cpf = "12345678901"
            };

            mockservice
                .Setup(service => service.AddUser(It.IsAny<Users>()))
                .ReturnsAsync(user);

            var controller = new UsersController(mockservice.Object);

            var result = await controller.CreateUser(userDto);

            var okResult = Assert.IsType<CreatedAtRouteResult>(result.Result);

            var response = Assert.IsType<UserResponseDto>(okResult.Value);

            Assert.Equal(1, response.Id);
            Assert.Equal("Thiago", response.Name);
            mockservice.Verify(service => service.AddUser(It.IsAny<Users>()), Times.Once);
        }

        [Fact]
        public async Task UpdateUser_ReturnNoContent_WhenUserIsUpdated()
        {
            var mockservice = new Mock<IUserService>();

            var user = new Users
            {
                Id = 1,
                Name = "Thiago",
                Age = 25,
                Country = "Brasil",
                Cpf = "12345678901"
            };

            var userDto = new UpdateUserDto
            {
                Name = "Thiago",
                Age = 25,
                Country = "Brasil",
                Cpf = "12345678901"
            };

            mockservice
                .Setup(service => service.UpdateUser(It.IsAny<Users>(), 1))
                .ReturnsAsync(user);

            var controller = new UsersController(mockservice.Object);

            var result = await controller.UpdateUser(userDto, 1);

            var okResult = Assert.IsType<NoContentResult>(result.Result);

            mockservice.Verify(service => service.UpdateUser(It.IsAny<Users>(), 1), Times.Once);
        }

        [Fact]
        public async Task DeleteUser_ReturnNoContent_WhenUserIsDeleted()
        {
            var mockservice = new Mock<IUserService>();

            var user = new Users
            {
                Id = 1,
                Name = "Thiago",
                Age = 25,
                Country = "Brasil",
                Cpf = "12345678901"
            };

            mockservice
                .Setup(service => service.RemoveUser(user.Id))
                .ReturnsAsync(user);

            var controller = new UsersController(mockservice.Object);

            var result = await controller.DeleteUser(user.Id);

            Assert.IsType<NoContentResult>(result.Result);

            mockservice.Verify(service => service.RemoveUser(user.Id), Times.Once);
        }

        [Fact]
        public async Task DeleteUser_ReturnNotFound_WhenUserDoesNotExists()
        {
            var mockservice = new Mock<IUserService>();

            var user = new Users
            {
                Id = 10,
                Name = "Thiago",
                Age = 25,
                Country = "Brasil",
                Cpf = "12345678901"
            };

            mockservice
                .Setup(service => service.RemoveUser(user.Id))
                .ReturnsAsync((Users)null);

            var controller = new UsersController(mockservice.Object);

            var result = await controller.DeleteUser(user.Id);

            Assert.IsType<NotFoundResult>(result.Result);

            mockservice.Verify(service => service.RemoveUser(user.Id), Times.Once);
        }

        [Fact]
        public async Task GetUser_ReturnNotFound_WhenUserDoesNotExists()
        {
            var mockservice = new Mock<IUserService>();

            mockservice
                .Setup(service => service.GetUserById(10))
                .ReturnsAsync((Users)null);

            var controller = new UsersController(mockservice.Object);

            var result = await controller.GetUsersById(10);

            Assert.IsType<NotFoundResult>(result.Result);

            mockservice.Verify(service => service.GetUserById(10), Times.Once());
        }
    }
}
