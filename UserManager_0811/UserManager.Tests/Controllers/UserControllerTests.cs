using AutoMapper;
using Moq;
using System;
using System.Collections.Generic;
using System.Text;
using UserManager.Controllers;
using UserManager.DTO;
using UserManager.Models;
using UserManager.Services;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace UserManager.Tests.Controllers
{
    public class UserControllerTests
    {
        private readonly UsersController _usersController;
        private readonly Mock<IUserService> _userServiceMock;
        private readonly Mock<IMapper> _mapperMock;

        public UserControllerTests()
        { 
            _mapperMock = new Mock<IMapper>();
            _userServiceMock = new Mock<IUserService>();

            _usersController = new UsersController(
                _userServiceMock.Object
                );
        }
        [Fact]
        public async Task GetById_WhenUserExist_ReturnsOkObjectResult()
        {
            //Arange
            var userId = Guid.NewGuid();
            var user = new UserDTO { Id = userId, Email = "test@test.com", FirstName = "Name", LastName = "lastName" };

            _userServiceMock.Setup(ser => ser.GetUserByIdAsync(userId)).ReturnsAsync(user);

            //Act
            var result = await _usersController.GetById(userId);

            //Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.Equal(200, okResult.StatusCode);
        }
    }
}
