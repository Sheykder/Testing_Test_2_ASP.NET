namespace UserManagementSystem.Tests;

using System.Data.SqlClient;
using UserManagementSystem.Data;
using UserManagementSystem.Domain;
using Xunit;

[Collection("Database")]
public class UserRepositoryIntegrationTests : IAsyncLifetime
{
    private readonly string _testConnectionString;
    private readonly string _databaseName = $"TestUserManagement_{Guid.NewGuid():N}";
    private IUserRepository _userRepository = null!;

    public UserRepositoryIntegrationTests()
    {
        _testConnectionString = @"Server=(LocalDB)\mssqllocaldb;Integrated Security=true;";
    }

    public async Task InitializeAsync()
    {
        // Create test database
        using (var connection = new SqlConnection(_testConnectionString))
        {
            await connection.OpenAsync();
            using (var command = connection.CreateCommand())
            {
                command.CommandText = $"CREATE DATABASE [{_databaseName}]";
                await command.ExecuteNonQueryAsync();
            }
        }

        // Create Users table
        var dbConnectionString = $@"Server=(LocalDB)\mssqllocaldb;Database={_databaseName};Integrated Security=true;";
        using (var connection = new SqlConnection(dbConnectionString))
        {
            await connection.OpenAsync();
            using (var command = connection.CreateCommand())
            {
                command.CommandText = @"
                    CREATE TABLE [dbo].[Users] (
                        [Id] INT IDENTITY(1,1) PRIMARY KEY,
                        [Username] NVARCHAR(50) NOT NULL UNIQUE,
                        [Email] NVARCHAR(100) NOT NULL UNIQUE,
                        [PasswordHash] NVARCHAR(MAX) NOT NULL,
                        [Role] NVARCHAR(20) NOT NULL DEFAULT 'User',
                        [CreatedAt] DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
                        [UpdatedAt] DATETIME2 NULL,
                        [IsActive] BIT NOT NULL DEFAULT 1
                    );
                    
                    CREATE INDEX IX_Users_Username ON [dbo].[Users]([Username]);
                    CREATE INDEX IX_Users_Email ON [dbo].[Users]([Email]);
                ";
                await command.ExecuteNonQueryAsync();
            }
        }

        _userRepository = new UserRepository(dbConnectionString);
    }

    public async Task DisposeAsync()
    {
        // Drop test database
        using (var connection = new SqlConnection(_testConnectionString))
        {
            await connection.OpenAsync();
            using (var command = connection.CreateCommand())
            {
                command.CommandText = $@"
                    ALTER DATABASE [{_databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                    DROP DATABASE [{_databaseName}];
                ";
                await command.ExecuteNonQueryAsync();
            }
        }
    }

    #region CreateAsync Tests

    [Fact]
    public async Task CreateAsync_WithValidUser_ShouldInsertUser()
    {
        // Arrange
        var user = new User
        {
            Username = "testuser",
            Email = "test@example.com",
            PasswordHash = "hashedpassword",
            Role = UserRole.User,
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        // Act
        var userId = await _userRepository.CreateAsync(user);

        // Assert
        Assert.True(userId > 0);
    }

    [Fact]
    public async Task CreateAsync_WithDuplicateUsername_ShouldThrowException()
    {
        // Arrange
        var user1 = new User
        {
            Username = "testuser",
            Email = "test1@example.com",
            PasswordHash = "hashedpassword",
            Role = UserRole.User,
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        var user2 = new User
        {
            Username = "testuser",
            Email = "test2@example.com",
            PasswordHash = "hashedpassword",
            Role = UserRole.User,
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        await _userRepository.CreateAsync(user1);

        // Act & Assert
        await Assert.ThrowsAsync<SqlException>(() => _userRepository.CreateAsync(user2));
    }

    #endregion

    #region GetByIdAsync Tests

    [Fact]
    public async Task GetByIdAsync_WithExistingUser_ShouldReturnUser()
    {
        // Arrange
        var user = new User
        {
            Username = "testuser",
            Email = "test@example.com",
            PasswordHash = "hashedpassword",
            Role = UserRole.User,
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        var userId = await _userRepository.CreateAsync(user);

        // Act
        var retrievedUser = await _userRepository.GetByIdAsync(userId);

        // Assert
        Assert.NotNull(retrievedUser);
        Assert.Equal(userId, retrievedUser.Id);
        Assert.Equal("testuser", retrievedUser.Username);
        Assert.Equal("test@example.com", retrievedUser.Email);
    }

    [Fact]
    public async Task GetByIdAsync_WithNonExistingId_ShouldReturnNull()
    {
        // Act
        var retrievedUser = await _userRepository.GetByIdAsync(999);

        // Assert
        Assert.Null(retrievedUser);
    }

    #endregion

    #region GetByUsernameAsync Tests

    [Fact]
    public async Task GetByUsernameAsync_WithExistingUsername_ShouldReturnUser()
    {
        // Arrange
        var user = new User
        {
            Username = "testuser",
            Email = "test@example.com",
            PasswordHash = "hashedpassword",
            Role = UserRole.User,
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        await _userRepository.CreateAsync(user);

        // Act
        var retrievedUser = await _userRepository.GetByUsernameAsync("testuser");

        // Assert
        Assert.NotNull(retrievedUser);
        Assert.Equal("testuser", retrievedUser.Username);
    }

    [Fact]
    public async Task GetByUsernameAsync_WithNonExistingUsername_ShouldReturnNull()
    {
        // Act
        var retrievedUser = await _userRepository.GetByUsernameAsync("nonexistent");

        // Assert
        Assert.Null(retrievedUser);
    }

    #endregion

    #region GetByEmailAsync Tests

    [Fact]
    public async Task GetByEmailAsync_WithExistingEmail_ShouldReturnUser()
    {
        // Arrange
        var user = new User
        {
            Username = "testuser",
            Email = "test@example.com",
            PasswordHash = "hashedpassword",
            Role = UserRole.User,
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        await _userRepository.CreateAsync(user);

        // Act
        var retrievedUser = await _userRepository.GetByEmailAsync("test@example.com");

        // Assert
        Assert.NotNull(retrievedUser);
        Assert.Equal("test@example.com", retrievedUser.Email);
    }

    #endregion

    #region GetAllAsync Tests

    [Fact]
    public async Task GetAllAsync_WithMultipleUsers_ShouldReturnAllUsers()
    {
        // Arrange
        var users = new[]
        {
            new User { Username = "user1", Email = "user1@example.com", PasswordHash = "hash1", Role = UserRole.User, CreatedAt = DateTime.UtcNow, IsActive = true },
            new User { Username = "user2", Email = "user2@example.com", PasswordHash = "hash2", Role = UserRole.User, CreatedAt = DateTime.UtcNow, IsActive = true },
            new User { Username = "user3", Email = "user3@example.com", PasswordHash = "hash3", Role = UserRole.Admin, CreatedAt = DateTime.UtcNow, IsActive = true }
        };

        foreach (var user in users)
        {
            await _userRepository.CreateAsync(user);
        }

        // Act
        var allUsers = await _userRepository.GetAllAsync();

        // Assert
        Assert.NotNull(allUsers);
        Assert.Equal(3, allUsers.Count());
    }

    #endregion

    #region UpdateAsync Tests

    [Fact]
    public async Task UpdateAsync_WithValidData_ShouldUpdateUser()
    {
        // Arrange
        var user = new User
        {
            Username = "testuser",
            Email = "test@example.com",
            PasswordHash = "hashedpassword",
            Role = UserRole.User,
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        var userId = await _userRepository.CreateAsync(user);
        user.Id = userId;
        user.Username = "updateduser";
        user.Email = "updated@example.com";
        user.UpdatedAt = DateTime.UtcNow;

        // Act
        var result = await _userRepository.UpdateAsync(user);

        // Assert
        Assert.True(result);

        var updatedUser = await _userRepository.GetByIdAsync(userId);
        Assert.NotNull(updatedUser);
        Assert.Equal("updateduser", updatedUser.Username);
        Assert.Equal("updated@example.com", updatedUser.Email);
        Assert.NotNull(updatedUser.UpdatedAt);
    }

    [Fact]
    public async Task UpdateAsync_WithNonExistingUser_ShouldReturnFalse()
    {
        // Arrange
        var user = new User { Id = 999, Username = "testuser" };

        // Act
        var result = await _userRepository.UpdateAsync(user);

        // Assert
        Assert.False(result);
    }

    #endregion

    #region DeleteAsync Tests

    [Fact]
    public async Task DeleteAsync_WithExistingUser_ShouldDeleteUser()
    {
        // Arrange
        var user = new User
        {
            Username = "testuser",
            Email = "test@example.com",
            PasswordHash = "hashedpassword",
            Role = UserRole.User,
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        var userId = await _userRepository.CreateAsync(user);

        // Act
        var result = await _userRepository.DeleteAsync(userId);

        // Assert
        Assert.True(result);

        var deletedUser = await _userRepository.GetByIdAsync(userId);
        Assert.Null(deletedUser);
    }

    [Fact]
    public async Task DeleteAsync_WithNonExistingUser_ShouldReturnFalse()
    {
        // Act
        var result = await _userRepository.DeleteAsync(999);

        // Assert
        Assert.False(result);
    }

    #endregion
}
