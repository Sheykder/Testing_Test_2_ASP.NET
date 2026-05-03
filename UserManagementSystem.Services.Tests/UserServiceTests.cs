namespace UserManagementSystem.Services.Tests;

using Moq;
using UserManagementSystem.Data;
using UserManagementSystem.Domain;
using Xunit;

public class UserServiceTests
{
    private readonly Mock<IUserRepository> _mockUserRepository;
    private readonly Mock<IAccessControl> _mockAccessControl;
    private readonly UserService _userService;

    public UserServiceTests()
    {
        _mockUserRepository = new Mock<IUserRepository>();
        _mockAccessControl = new Mock<IAccessControl>();
        _userService = new UserService(_mockUserRepository.Object, _mockAccessControl.Object);
    }

    #region RegisterUserAsync Tests

    [Fact]
    public async Task RegisterUserAsync_WithValidData_ShouldCreateUser()
    {
        // Arrange
        var request = new CreateUserRequest
        {
            Username = "testuser",
            Email = "test@example.com",
            Password = "password123"
        };

        _mockAccessControl.Setup(x => x.CanCreateUser(UserRole.User)).Returns(true);
        _mockUserRepository.Setup(x => x.GetByUsernameAsync(request.Username, default)).ReturnsAsync((User?)null);
        _mockUserRepository.Setup(x => x.GetByEmailAsync(request.Email, default)).ReturnsAsync((User?)null);
        _mockUserRepository.Setup(x => x.CreateAsync(It.IsAny<User>(), default)).ReturnsAsync(1);

        // Act
        var result = await _userService.RegisterUserAsync(request, UserRole.User);

        // Assert
        Assert.Equal(1, result);
        _mockUserRepository.Verify(x => x.CreateAsync(It.IsAny<User>(), default), Times.Once);
    }

    [Fact]
    public async Task RegisterUserAsync_WithEmptyUsername_ShouldThrowArgumentException()
    {
        // Arrange
        var request = new CreateUserRequest
        {
            Username = "",
            Email = "test@example.com",
            Password = "password123"
        };

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            _userService.RegisterUserAsync(request));
        Assert.Contains("Username cannot be empty", exception.Message);
    }

    [Fact]
    public async Task RegisterUserAsync_WithShortUsername_ShouldThrowArgumentException()
    {
        // Arrange
        var request = new CreateUserRequest
        {
            Username = "ab",
            Email = "test@example.com",
            Password = "password123"
        };

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            _userService.RegisterUserAsync(request));
        Assert.Contains("Username must be between 3 and 50 characters", exception.Message);
    }

    [Fact]
    public async Task RegisterUserAsync_WithInvalidEmail_ShouldThrowArgumentException()
    {
        // Arrange
        var request = new CreateUserRequest
        {
            Username = "testuser",
            Email = "invalid-email",
            Password = "password123"
        };

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            _userService.RegisterUserAsync(request));
        Assert.Contains("Invalid email format", exception.Message);
    }

    [Fact]
    public async Task RegisterUserAsync_WithShortPassword_ShouldThrowArgumentException()
    {
        // Arrange
        var request = new CreateUserRequest
        {
            Username = "testuser",
            Email = "test@example.com",
            Password = "12345"
        };

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            _userService.RegisterUserAsync(request));
        Assert.Contains("Password must be at least 6 characters long", exception.Message);
    }

    [Fact]
    public async Task RegisterUserAsync_WithDuplicateUsername_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var request = new CreateUserRequest
        {
            Username = "testuser",
            Email = "test@example.com",
            Password = "password123"
        };

        var existingUser = new User { Id = 1, Username = "testuser" };

        _mockAccessControl.Setup(x => x.CanCreateUser(UserRole.User)).Returns(true);
        _mockUserRepository.Setup(x => x.GetByUsernameAsync(request.Username, default))
            .ReturnsAsync(existingUser);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _userService.RegisterUserAsync(request));
        Assert.Contains("already taken", exception.Message);
    }

    [Fact]
    public async Task RegisterUserAsync_WithoutPermission_ShouldThrowUnauthorizedAccessException()
    {
        // Arrange
        var request = new CreateUserRequest
        {
            Username = "testuser",
            Email = "test@example.com",
            Password = "password123"
        };

        _mockAccessControl.Setup(x => x.CanCreateUser(UserRole.User)).Returns(false);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _userService.RegisterUserAsync(request, UserRole.User));
        Assert.Contains("cannot create users", exception.Message);
    }

    [Fact]
    public async Task RegisterUserAsync_PasswordShouldBeHashed()
    {
        // Arrange
        var request = new CreateUserRequest
        {
            Username = "testuser",
            Email = "test@example.com",
            Password = "password123"
        };

        User? capturedUser = null;

        _mockAccessControl.Setup(x => x.CanCreateUser(UserRole.User)).Returns(true);
        _mockUserRepository.Setup(x => x.GetByUsernameAsync(request.Username, default)).ReturnsAsync((User?)null);
        _mockUserRepository.Setup(x => x.GetByEmailAsync(request.Email, default)).ReturnsAsync((User?)null);
        _mockUserRepository.Setup(x => x.CreateAsync(It.IsAny<User>(), default))
            .Callback<User, CancellationToken>((user, _) => capturedUser = user)
            .ReturnsAsync(1);

        // Act
        await _userService.RegisterUserAsync(request);

        // Assert
        Assert.NotNull(capturedUser);
        Assert.NotEqual("password123", capturedUser.PasswordHash);
        Assert.True(capturedUser.PasswordHash.Length > 0);
    }

    #endregion

    #region UpdateUserAsync Tests

    [Fact]
    public async Task UpdateUserAsync_WithValidData_ShouldUpdateUser()
    {
        // Arrange
        var existingUser = new User
        {
            Id = 1,
            Username = "oldusername",
            Email = "old@example.com"
        };

        var request = new UpdateUserRequest
        {
            Username = "newusername",
            Email = "new@example.com"
        };

        _mockUserRepository.Setup(x => x.GetByIdAsync(1, default)).ReturnsAsync(existingUser);
        _mockUserRepository.Setup(x => x.GetByUsernameAsync(request.Username, default)).ReturnsAsync((User?)null);
        _mockUserRepository.Setup(x => x.GetByEmailAsync(request.Email, default)).ReturnsAsync((User?)null);
        _mockUserRepository.Setup(x => x.UpdateAsync(It.IsAny<User>(), default)).ReturnsAsync(true);

        // Act
        var result = await _userService.UpdateUserAsync(1, request);

        // Assert
        Assert.True(result);
        _mockUserRepository.Verify(x => x.UpdateAsync(It.IsAny<User>(), default), Times.Once);
    }

    [Fact]
    public async Task UpdateUserAsync_UserNotFound_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var request = new UpdateUserRequest { Username = "newname" };
        _mockUserRepository.Setup(x => x.GetByIdAsync(999, default)).ReturnsAsync((User?)null);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _userService.UpdateUserAsync(999, request));
        Assert.Contains("not found", exception.Message);
    }

    #endregion

    #region ChangePasswordAsync Tests

    [Fact]
    public async Task ChangePasswordAsync_WithValidPasswords_ShouldChangePassword()
    {
        // Arrange
        var existingUser = new User
        {
            Id = 1,
            Username = "testuser",
            Email = "test@example.com",
            PasswordHash = "gB2A2c+NQlJxhTuFHl3FMXZmyMSk+ILLdlyT2KcBrFw=" // Hash of "password123"
        };

        _mockUserRepository.Setup(x => x.GetByIdAsync(1, default)).ReturnsAsync(existingUser);
        _mockUserRepository.Setup(x => x.UpdateAsync(It.IsAny<User>(), default)).ReturnsAsync(true);

        // Act
        var result = await _userService.ChangePasswordAsync(1, "password123", "newpassword456");

        // Assert
        Assert.True(result);
        _mockUserRepository.Verify(x => x.UpdateAsync(It.IsAny<User>(), default), Times.Once);
    }

    [Fact]
    public async Task ChangePasswordAsync_WithEmptyCurrentPassword_ShouldThrowArgumentException()
    {
        // Act & Assert
        var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            _userService.ChangePasswordAsync(1, "", "newpassword456"));
        Assert.Contains("cannot be empty", exception.Message);
    }

    [Fact]
    public async Task ChangePasswordAsync_WithSamePassword_ShouldThrowArgumentException()
    {
        // Arrange
        var existingUser = new User
        {
            Id = 1,
            PasswordHash = "gB2A2c+NQlJxhTuFHl3FMXZmyMSk+ILLdlyT2KcBrFw="
        };

        _mockUserRepository.Setup(x => x.GetByIdAsync(1, default)).ReturnsAsync(existingUser);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            _userService.ChangePasswordAsync(1, "password123", "password123"));
        Assert.Contains("must be different", exception.Message);
    }

    [Fact]
    public async Task ChangePasswordAsync_WithIncorrectCurrentPassword_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var existingUser = new User
        {
            Id = 1,
            PasswordHash = "gB2A2c+NQlJxhTuFHl3FMXZmyMSk+ILLdlyT2KcBrFw="
        };

        _mockUserRepository.Setup(x => x.GetByIdAsync(1, default)).ReturnsAsync(existingUser);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _userService.ChangePasswordAsync(1, "wrongpassword", "newpassword456"));
        Assert.Contains("incorrect", exception.Message);
    }

    #endregion

    #region GetUserAsync Tests

    [Fact]
    public async Task GetUserAsync_WithExistingUser_ShouldReturnUserDto()
    {
        // Arrange
        var user = new User
        {
            Id = 1,
            Username = "testuser",
            Email = "test@example.com",
            Role = UserRole.User
        };

        _mockUserRepository.Setup(x => x.GetByIdAsync(1, default)).ReturnsAsync(user);

        // Act
        var result = await _userService.GetUserAsync(1);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(1, result.Id);
        Assert.Equal("testuser", result.Username);
        Assert.Equal("test@example.com", result.Email);
    }

    [Fact]
    public async Task GetUserAsync_WithNonExistingUser_ShouldReturnNull()
    {
        // Arrange
        _mockUserRepository.Setup(x => x.GetByIdAsync(999, default)).ReturnsAsync((User?)null);

        // Act
        var result = await _userService.GetUserAsync(999);

        // Assert
        Assert.Null(result);
    }

    #endregion

    #region DeleteUserAsync Tests

    [Fact]
    public async Task DeleteUserAsync_WithExistingUser_ShouldDeleteUser()
    {
        // Arrange
        var user = new User { Id = 1, Username = "testuser" };
        _mockUserRepository.Setup(x => x.GetByIdAsync(1, default)).ReturnsAsync(user);
        _mockUserRepository.Setup(x => x.DeleteAsync(1, default)).ReturnsAsync(true);

        // Act
        var result = await _userService.DeleteUserAsync(1);

        // Assert
        Assert.True(result);
        _mockUserRepository.Verify(x => x.DeleteAsync(1, default), Times.Once);
    }

    #endregion
}
