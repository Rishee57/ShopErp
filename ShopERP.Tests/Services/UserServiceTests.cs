using Xunit;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ShopERP.Application.DTOs.Users;
using ShopERP.Application.Services;
using ShopERP.Domain.Entities;
using ShopERP.Domain.Interfaces.Repositories;

namespace ShopERP.Tests.Services;

public sealed class UserServiceTests
{
    private readonly Mock<IUserRepository> _repoMock = new();
    private readonly UserService _sut;

    public UserServiceTests()
    {
        _sut = new UserService(_repoMock.Object, NullLogger<UserService>.Instance);
    }

    [Fact]
    public async Task GetAllUsersAsync_ReturnsSuccess_WhenUsersExist()
    {
        // Arrange
        _repoMock.Setup(r => r.GetAllAsync(default))
            .ReturnsAsync(new List<User>
            {
                new() { Id = 1, Username = "admin", FullName = "Admin User", Role = "Admin", IsActive = true }
            }.AsReadOnly());

        // Act
        var result = await _sut.GetAllUsersAsync();

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Single(result.Value!);
        Assert.Equal("admin", result.Value![0].Username);
    }

    [Fact]
    public async Task GetAllUsersAsync_ReturnsFailure_WhenRepositoryThrows()
    {
        // Arrange
        _repoMock.Setup(r => r.GetAllAsync(default))
            .ThrowsAsync(new InvalidOperationException("DB error"));

        // Act
        var result = await _sut.GetAllUsersAsync();

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal("Failed to load users.", result.Error);
    }

    [Fact]
    public async Task CreateUserAsync_ReturnsFailure_WhenUsernameIsEmpty()
    {
        // Act
        var result = await _sut.CreateUserAsync(new CreateUserDto { Username = "", FullName = "Test" });

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal("Username is required.", result.Error);
    }

    [Fact]
    public async Task CreateUserAsync_ReturnsFailure_WhenUsernameAlreadyTaken()
    {
        // Arrange
        _repoMock.Setup(r => r.UsernameExistsAsync("admin", default)).ReturnsAsync(true);

        // Act
        var result = await _sut.CreateUserAsync(
            new CreateUserDto { Username = "admin", FullName = "Test", Password = "pass" });

        // Assert
        Assert.True(result.IsFailure);
        Assert.Contains("already taken", result.Error);
    }

    [Fact]
    public async Task AuthenticateAsync_ReturnsFailure_WhenUserNotFound()
    {
        // Arrange
        _repoMock.Setup(r => r.GetByUsernameAsync("unknown", default)).ReturnsAsync((User?)null);

        // Act
        var result = await _sut.AuthenticateAsync("unknown", "pass");

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal("Invalid username or password.", result.Error);
    }

    [Fact]
    public async Task DeactivateUserAsync_ReturnsSuccess_WhenUserExists()
    {
        // Arrange
        _repoMock.Setup(r => r.DeactivateAsync(1, default)).ReturnsAsync(true);

        // Act
        var result = await _sut.DeactivateUserAsync(1);

        // Assert
        Assert.True(result.IsSuccess);
    }
}
