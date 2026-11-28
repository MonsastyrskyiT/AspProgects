using Moq;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using UserManager.DTO;
using UserManager.Models;
using UserManager.Services;

namespace UserManager.Tests.Integration
{
    public class UserControllerIntegrationTests : IClassFixture<UserManagerWebApplicationFactory>
    {
        private readonly HttpClient _client;
        private readonly UserManagerWebApplicationFactory _factory;

        public UserControllerIntegrationTests( UserManagerWebApplicationFactory factory)
        {
            _client = factory.CreateClient();
            _factory = factory;
            _factory.UserService.Reset();
        }

        [Fact]
        public async Task GetById_WhenUserExist_Returns200Ok_WithUserDto()
        {
            var userId = Guid.NewGuid();
            var expectedUser = new UserDTO
            {
                Id = userId,
                FirstName = "Test",
                Email = "test@test.com",
                LastName = "Test"
            };
            _factory.UserService.Setup(repo => repo.GetUserByIdAsync(userId)).ReturnsAsync(expectedUser);
            var response = await _client.GetAsync($"api/users/get/{userId}");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var resultDto = await response.Content.ReadFromJsonAsync<UserDTO>();
            Assert.NotNull(resultDto);
            Assert.Equal(userId, resultDto.Id);
            Assert.Equal("test@test.com", resultDto.Email);
            _factory.UserService.Verify(repo => repo.GetUserByIdAsync(userId), Times.Once());
        }


        [Fact]
        public async Task GetAll_WhenNoUsers_ReturnsEmptyList()
        {
            // Arrange
            _factory.UserService
                .Setup(s => s.GetUsersAsync())
                .ReturnsAsync(new List<UserDTO>());

            // Act
            var response = await _client.GetAsync("/api/Users");

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var result = await response.Content
                .ReadFromJsonAsync<List<UserDTO>>();

            Assert.NotNull(result);
            Assert.Empty(result);
        }

        [Fact]
        public async Task GetById_WhenUserNotExist_Returns404NotFound()
        {
            // Arrange
            var userId = Guid.NewGuid();

            _factory.UserService
                .Setup(s => s.GetUserByIdAsync(userId))
                .ReturnsAsync((UserDTO)null!);

            // Act
            var response = await _client.GetAsync(
                $"/api/Users/get/{userId}");

            // Assert
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

            _factory.UserService.Verify(
                s => s.GetUserByIdAsync(userId), Times.Once());
        }


        [Fact]
        public async Task Create_WhenUserValid_Returns201Created()
        {
            // Arrange
            var createDto = new CreateUserDTO
            {
                FirstName = "Alex",
                LastName = "Johnson",
                Email = "alex@test.com",
                Role = "User"
            };

            var createdUser = new UserDTO
            {
                Id = Guid.NewGuid(),
                FirstName = createDto.FirstName,
                LastName = createDto.LastName,
                Email = createDto.Email,
                Role = createDto.Role
            };

            _factory.UserService
                .Setup(s => s.CreateAsync(
                    It.IsAny<CreateUserDTO>()))
                .ReturnsAsync(createdUser);

            // Act
            var response = await _client.PostAsJsonAsync("/api/Users", createDto);

            // Assert
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);

            var result = await response.Content
                .ReadFromJsonAsync<UserDTO>();

            Assert.NotNull(result);
            Assert.Equal(createdUser.Id, result.Id);
            Assert.Equal("alex@test.com", result.Email);

            Assert.NotNull(response.Headers.Location);
            Assert.Contains(
                createdUser.Id.ToString(),
                response.Headers.Location.ToString());

            _factory.UserService.Verify(
                s => s.CreateAsync(
                    It.IsAny<CreateUserDTO>()),
                Times.Once());
        }



        [Fact]
        public async Task Delete_WhenUserExist_Returns204NoContent()
        {
            // Arrange
            var userId = Guid.NewGuid();

            _factory.UserService
                .Setup(s => s.DeleteAsync(userId))
                .ReturnsAsync(true);

            // Act
            var response = await _client.DeleteAsync(
                $"/api/Users/{userId}");

            // Assert
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

            _factory.UserService.Verify(
                s => s.DeleteAsync(userId), Times.Once());
        }

        [Fact]
        public async Task Delete_WhenUserNotExist_Returns404NotFound()
        {
            // Arrange
            var userId = Guid.NewGuid();

            _factory.UserService
                .Setup(s => s.DeleteAsync(userId))
                .ReturnsAsync(false);

            // Act
            var response = await _client.DeleteAsync(
                $"/api/Users/{userId}");

            // Assert
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

            _factory.UserService.Verify(
                s => s.DeleteAsync(userId), Times.Once());
        }

    }
}