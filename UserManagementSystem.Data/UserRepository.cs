namespace UserManagementSystem.Data;

using System.Data;
using System.Data.SqlClient;
using Dapper;
using UserManagementSystem.Domain;

public class UserRepository : IUserRepository
{
    private readonly string _connectionString;

    public UserRepository(string connectionString)
    {
        _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
    }

    public async Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        const string sql = "SELECT Id, Username, Email, PasswordHash, Role, CreatedAt, UpdatedAt, IsActive FROM Users WHERE Id = @Id";
        
        using (var connection = new SqlConnection(_connectionString))
        {
            await connection.OpenAsync(cancellationToken);
            return await connection.QueryFirstOrDefaultAsync<User>(sql, new { Id = id });
        }
    }

    public async Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default)
    {
        const string sql = "SELECT Id, Username, Email, PasswordHash, Role, CreatedAt, UpdatedAt, IsActive FROM Users WHERE Username = @Username";
        
        using (var connection = new SqlConnection(_connectionString))
        {
            await connection.OpenAsync(cancellationToken);
            return await connection.QueryFirstOrDefaultAsync<User>(sql, new { Username = username });
        }
    }

    public async Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        const string sql = "SELECT Id, Username, Email, PasswordHash, Role, CreatedAt, UpdatedAt, IsActive FROM Users WHERE Email = @Email";
        
        using (var connection = new SqlConnection(_connectionString))
        {
            await connection.OpenAsync(cancellationToken);
            return await connection.QueryFirstOrDefaultAsync<User>(sql, new { Email = email });
        }
    }

    public async Task<IEnumerable<User>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        const string sql = "SELECT Id, Username, Email, PasswordHash, Role, CreatedAt, UpdatedAt, IsActive FROM Users ORDER BY CreatedAt DESC";
        
        using (var connection = new SqlConnection(_connectionString))
        {
            await connection.OpenAsync(cancellationToken);
            return await connection.QueryAsync<User>(sql);
        }
    }

    public async Task<int> CreateAsync(User user, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            INSERT INTO Users (Username, Email, PasswordHash, Role, CreatedAt, IsActive)
            VALUES (@Username, @Email, @PasswordHash, @Role, @CreatedAt, @IsActive);
            SELECT CAST(SCOPE_IDENTITY() as int);";
        
        using (var connection = new SqlConnection(_connectionString))
        {
            await connection.OpenAsync(cancellationToken);
            return await connection.QuerySingleAsync<int>(sql, user);
        }
    }

    public async Task<bool> UpdateAsync(User user, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE Users 
            SET Username = @Username, 
                Email = @Email, 
                PasswordHash = @PasswordHash, 
                Role = @Role,
                UpdatedAt = @UpdatedAt,
                IsActive = @IsActive
            WHERE Id = @Id";
        
        using (var connection = new SqlConnection(_connectionString))
        {
            await connection.OpenAsync(cancellationToken);
            var result = await connection.ExecuteAsync(sql, user);
            return result > 0;
        }
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        const string sql = "DELETE FROM Users WHERE Id = @Id";
        
        using (var connection = new SqlConnection(_connectionString))
        {
            await connection.OpenAsync(cancellationToken);
            var result = await connection.ExecuteAsync(sql, new { Id = id });
            return result > 0;
        }
    }
}
