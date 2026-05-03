using System.Data.SqlClient;
using UserManagementSystem.Data;
using UserManagementSystem.Domain;
using Xunit;

namespace UserManagementSystem.Tests
{
    // Додаткові інтеграційні тести для демонстрації

    [Collection("Database")]
    public class AdvancedIntegrationTests : IAsyncLifetime
    {
        private readonly string _testConnectionString;
        private readonly string _databaseName = $"AdvancedTest_{Guid.NewGuid():N}";
        private IUserRepository _userRepository = null!;

        public AdvancedIntegrationTests()
        {
            _testConnectionString = @"Server=(LocalDB)\mssqllocaldb;Integrated Security=true;";
        }

        public async Task InitializeAsync()
        {
            // Створення тестової БД
            using (var connection = new SqlConnection(_testConnectionString))
            {
                await connection.OpenAsync();
                using (var command = connection.CreateCommand())
                {
                    command.CommandText = $"CREATE DATABASE [{_databaseName}]";
                    await command.ExecuteNonQueryAsync();
                }
            }

            // Створення таблиці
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
            // Видалення тестової БД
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

        [Fact]
        public async Task BulkInsert_ShouldInsertMultipleUsers()
        {
            // Arrange
            var users = new List<User>
            {
                new User { Username = "user1", Email = "user1@test.com", PasswordHash = "hash1", Role = UserRole.User, CreatedAt = DateTime.UtcNow, IsActive = true },
                new User { Username = "user2", Email = "user2@test.com", PasswordHash = "hash2", Role = UserRole.User, CreatedAt = DateTime.UtcNow, IsActive = true },
                new User { Username = "user3", Email = "user3@test.com", PasswordHash = "hash3", Role = UserRole.Admin, CreatedAt = DateTime.UtcNow, IsActive = true }
            };

            // Act
            foreach (var user in users)
            {
                await _userRepository.CreateAsync(user);
            }

            // Assert
            var allUsers = await _userRepository.GetAllAsync();
            Assert.Equal(3, allUsers.Count());
        }

        [Fact]
        public async Task ConcurrentOperations_ShouldHandleConcurrency()
        {
            // Arrange
            var user = new User
            {
                Username = "concurrent_user",
                Email = "concurrent@test.com",
                PasswordHash = "hash",
                Role = UserRole.User,
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };

            var userId = await _userRepository.CreateAsync(user);

            // Act - одночасні операції читання
            var tasks = new List<Task<User?>>();
            for (int i = 0; i < 10; i++)
            {
                tasks.Add(_userRepository.GetByIdAsync(userId));
            }

            var results = await Task.WhenAll(tasks);

            // Assert
            Assert.All(results, result => Assert.NotNull(result));
            Assert.All(results, result => Assert.Equal(userId, result!.Id));
        }

        [Fact]
        public async Task UpdateWithOptimisticConcurrency_ShouldUpdateSuccessfully()
        {
            // Arrange
            var user = new User
            {
                Username = "optimistic_user",
                Email = "optimistic@test.com",
                PasswordHash = "hash",
                Role = UserRole.User,
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };

            var userId = await _userRepository.CreateAsync(user);
            var retrievedUser = await _userRepository.GetByIdAsync(userId);
            Assert.NotNull(retrievedUser);

            // Act
            retrievedUser.Username = "updated_optimistic_user";
            retrievedUser.UpdatedAt = DateTime.UtcNow;
            var updateResult = await _userRepository.UpdateAsync(retrievedUser);

            // Assert
            Assert.True(updateResult);
            var updatedUser = await _userRepository.GetByIdAsync(userId);
            Assert.NotNull(updatedUser);
            Assert.Equal("updated_optimistic_user", updatedUser.Username);
            Assert.NotNull(updatedUser.UpdatedAt);
        }

        [Fact]
        public async Task GetAllAsync_ShouldReturnUsersOrderedByCreationDate()
        {
            // Arrange
            var baseTime = DateTime.UtcNow;
            var users = new[]
            {
                new User { Username = "user_a", Email = "a@test.com", PasswordHash = "hash", Role = UserRole.User, CreatedAt = baseTime.AddMinutes(1), IsActive = true },
                new User { Username = "user_b", Email = "b@test.com", PasswordHash = "hash", Role = UserRole.User, CreatedAt = baseTime.AddMinutes(2), IsActive = true },
                new User { Username = "user_c", Email = "c@test.com", PasswordHash = "hash", Role = UserRole.User, CreatedAt = baseTime.AddMinutes(3), IsActive = true }
            };

            foreach (var user in users)
            {
                await _userRepository.CreateAsync(user);
            }

            // Act
            var allUsers = (await _userRepository.GetAllAsync()).ToList();

            // Assert
            Assert.Equal(3, allUsers.Count);
            // Перевірка порядку (DESC за CreatedAt)
            Assert.Equal("user_c", allUsers[0].Username);
            Assert.Equal("user_b", allUsers[1].Username);
            Assert.Equal("user_a", allUsers[2].Username);
        }

        [Fact]
        public async Task SoftDelete_ShouldMarkAsInactive()
        {
            // Arrange
            var user = new User
            {
                Username = "soft_delete_user",
                Email = "soft@test.com",
                PasswordHash = "hash",
                Role = UserRole.User,
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };

            var userId = await _userRepository.CreateAsync(user);

            // Act - "soft delete" через оновлення
            var retrievedUser = await _userRepository.GetByIdAsync(userId);
            Assert.NotNull(retrievedUser);
            retrievedUser.IsActive = false;
            retrievedUser.UpdatedAt = DateTime.UtcNow;
            await _userRepository.UpdateAsync(retrievedUser);

            // Assert
            var updatedUser = await _userRepository.GetByIdAsync(userId);
            Assert.NotNull(updatedUser);
            Assert.False(updatedUser.IsActive);
        }

        [Fact]
        public async Task SearchByEmail_ShouldBeCaseInsensitive()
        {
            // Arrange
            var user = new User
            {
                Username = "case_test",
                Email = "Case@Test.Com",
                PasswordHash = "hash",
                Role = UserRole.User,
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };

            await _userRepository.CreateAsync(user);

            // Act
            var foundUser = await _userRepository.GetByEmailAsync("case@test.com");

            // Assert
            Assert.NotNull(foundUser);
            Assert.Equal("Case@Test.Com", foundUser.Email);
        }

        [Fact]
        public async Task UpdateNonExistentUser_ShouldReturnFalse()
        {
            // Arrange
            var nonExistentUser = new User
            {
                Id = 99999,
                Username = "nonexistent",
                Email = "nonexistent@test.com",
                PasswordHash = "hash",
                Role = UserRole.User,
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };

            // Act
            var result = await _userRepository.UpdateAsync(nonExistentUser);

            // Assert
            Assert.False(result);
        }

        [Fact]
        public async Task DeleteNonExistentUser_ShouldReturnFalse()
        {
            // Act
            var result = await _userRepository.DeleteAsync(99999);

            // Assert
            Assert.False(result);
        }

        [Fact]
        public async Task CreateUserWithSpecialCharacters_ShouldWork()
        {
            // Arrange
            var user = new User
            {
                Username = "user_with_underscores_and_numbers_123",
                Email = "special.chars+tag@example-domain.co.uk",
                PasswordHash = "hash",
                Role = UserRole.User,
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };

            // Act
            var userId = await _userRepository.CreateAsync(user);

            // Assert
            Assert.True(userId > 0);
            var retrievedUser = await _userRepository.GetByIdAsync(userId);
            Assert.NotNull(retrievedUser);
            Assert.Equal("user_with_underscores_and_numbers_123", retrievedUser.Username);
            Assert.Equal("special.chars+tag@example-domain.co.uk", retrievedUser.Email);
        }

        [Fact]
        public async Task MultipleUpdates_ShouldPreserveDataIntegrity()
        {
            // Arrange
            var user = new User
            {
                Username = "integrity_test",
                Email = "integrity@test.com",
                PasswordHash = "original_hash",
                Role = UserRole.User,
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };

            var userId = await _userRepository.CreateAsync(user);

            // Act - кілька оновлень
            for (int i = 1; i <= 5; i++)
            {
                var retrievedUser = await _userRepository.GetByIdAsync(userId);
                Assert.NotNull(retrievedUser);
                retrievedUser.Username = $"integrity_test_v{i}";
                retrievedUser.UpdatedAt = DateTime.UtcNow;
                await _userRepository.UpdateAsync(retrievedUser);
            }

            // Assert
            var finalUser = await _userRepository.GetByIdAsync(userId);
            Assert.NotNull(finalUser);
            Assert.Equal("integrity_test_v5", finalUser.Username);
            Assert.Equal("integrity@test.com", finalUser.Email); // Email не змінювався
            Assert.Equal("original_hash", finalUser.PasswordHash); // Hash не змінювався
        }
    }
}
