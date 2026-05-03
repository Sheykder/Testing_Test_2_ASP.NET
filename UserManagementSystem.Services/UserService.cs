namespace UserManagementSystem.Services;

using System.Security.Cryptography;
using System.Text;
using UserManagementSystem.Data;
using UserManagementSystem.Domain;

public interface IUserService
{
    Task<UserDto?> GetUserAsync(int id, CancellationToken cancellationToken = default);
    Task<IEnumerable<UserDto>> GetAllUsersAsync(CancellationToken cancellationToken = default);
    Task<int> RegisterUserAsync(CreateUserRequest request, UserRole role = UserRole.User, CancellationToken cancellationToken = default);
    Task<bool> UpdateUserAsync(int id, UpdateUserRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteUserAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> ChangePasswordAsync(int id, string currentPassword, string newPassword, CancellationToken cancellationToken = default);
}

public class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly IAccessControl _accessControl;

    public UserService(IUserRepository userRepository, IAccessControl? accessControl = null)
    {
        _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
        _accessControl = accessControl ?? new DefaultAccessControl();
    }

    public async Task<UserDto?> GetUserAsync(int id, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(id, cancellationToken);
        return user == null ? null : MapToDto(user);
    }

    public async Task<IEnumerable<UserDto>> GetAllUsersAsync(CancellationToken cancellationToken = default)
    {
        var users = await _userRepository.GetAllAsync(cancellationToken);
        return users.Select(MapToDto).ToList();
    }

    public async Task<int> RegisterUserAsync(CreateUserRequest request, UserRole role = UserRole.User, CancellationToken cancellationToken = default)
    {
        if (!_accessControl.CanCreateUser(role))
        {
            throw new UnauthorizedAccessException($"Role {role} cannot create users");
        }

        ValidateCreateUserRequest(request);

        // Check if username or email already exists
        var existingByUsername = await _userRepository.GetByUsernameAsync(request.Username, cancellationToken);
        if (existingByUsername != null)
        {
            throw new InvalidOperationException($"Username '{request.Username}' is already taken");
        }

        var existingByEmail = await _userRepository.GetByEmailAsync(request.Email, cancellationToken);
        if (existingByEmail != null)
        {
            throw new InvalidOperationException($"Email '{request.Email}' is already registered");
        }

        var passwordHash = HashPassword(request.Password);

        var user = new User
        {
            Username = request.Username,
            Email = request.Email,
            PasswordHash = passwordHash,
            Role = role,
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        return await _userRepository.CreateAsync(user, cancellationToken);
    }

    public async Task<bool> UpdateUserAsync(int id, UpdateUserRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(id, cancellationToken);
        if (user == null)
        {
            throw new InvalidOperationException($"User with id {id} not found");
        }

        ValidateUpdateUserRequest(request);

        // Check if new username is unique
        if (!string.IsNullOrEmpty(request.Username) && request.Username != user.Username)
        {
            var existingUser = await _userRepository.GetByUsernameAsync(request.Username, cancellationToken);
            if (existingUser != null)
            {
                throw new InvalidOperationException($"Username '{request.Username}' is already taken");
            }
            user.Username = request.Username;
        }

        // Check if new email is unique
        if (!string.IsNullOrEmpty(request.Email) && request.Email != user.Email)
        {
            var existingUser = await _userRepository.GetByEmailAsync(request.Email, cancellationToken);
            if (existingUser != null)
            {
                throw new InvalidOperationException($"Email '{request.Email}' is already registered");
            }
            user.Email = request.Email;
        }

        user.UpdatedAt = DateTime.UtcNow;

        return await _userRepository.UpdateAsync(user, cancellationToken);
    }

    public async Task<bool> DeleteUserAsync(int id, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(id, cancellationToken);
        if (user == null)
        {
            throw new InvalidOperationException($"User with id {id} not found");
        }

        return await _userRepository.DeleteAsync(id, cancellationToken);
    }

    public async Task<bool> ChangePasswordAsync(int id, string currentPassword, string newPassword, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(currentPassword) || string.IsNullOrWhiteSpace(newPassword))
        {
            throw new ArgumentException("Current and new passwords cannot be empty");
        }

        if (currentPassword.Length < 6 || newPassword.Length < 6)
        {
            throw new ArgumentException("Password must be at least 6 characters long");
        }

        if (currentPassword == newPassword)
        {
            throw new ArgumentException("New password must be different from current password");
        }

        var user = await _userRepository.GetByIdAsync(id, cancellationToken);
        if (user == null)
        {
            throw new InvalidOperationException($"User with id {id} not found");
        }

        if (!VerifyPassword(currentPassword, user.PasswordHash))
        {
            throw new InvalidOperationException("Current password is incorrect");
        }

        user.PasswordHash = HashPassword(newPassword);
        user.UpdatedAt = DateTime.UtcNow;

        return await _userRepository.UpdateAsync(user, cancellationToken);
    }

    private void ValidateCreateUserRequest(CreateUserRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Username))
        {
            throw new ArgumentException("Username cannot be empty");
        }

        if (request.Username.Length < 3 || request.Username.Length > 50)
        {
            throw new ArgumentException("Username must be between 3 and 50 characters");
        }

        if (!IsValidEmail(request.Email))
        {
            throw new ArgumentException("Invalid email format");
        }

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 6)
        {
            throw new ArgumentException("Password must be at least 6 characters long");
        }
    }

    private void ValidateUpdateUserRequest(UpdateUserRequest request)
    {
        if (!string.IsNullOrEmpty(request.Username) && (request.Username.Length < 3 || request.Username.Length > 50))
        {
            throw new ArgumentException("Username must be between 3 and 50 characters");
        }

        if (!string.IsNullOrEmpty(request.Email) && !IsValidEmail(request.Email))
        {
            throw new ArgumentException("Invalid email format");
        }
    }

    private bool IsValidEmail(string email)
    {
        try
        {
            var addr = new System.Net.Mail.MailAddress(email);
            return addr.Address == email;
        }
        catch
        {
            return false;
        }
    }

    private string HashPassword(string password)
    {
        using (var sha256 = SHA256.Create())
        {
            var hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
            return Convert.ToBase64String(hashedBytes);
        }
    }

    private bool VerifyPassword(string password, string hash)
    {
        var hashOfInput = HashPassword(password);
        return hashOfInput == hash;
    }

    private UserDto MapToDto(User user)
    {
        return new UserDto
        {
            Id = user.Id,
            Username = user.Username,
            Email = user.Email,
            Role = user.Role,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt,
            IsActive = user.IsActive
        };
    }
}

public class CreateUserRequest
{
    public string Username { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string Password { get; set; } = null!;
}

public class UpdateUserRequest
{
    public string? Username { get; set; }
    public string? Email { get; set; }
}

public class UserDto
{
    public int Id { get; set; }
    public string Username { get; set; } = null!;
    public string Email { get; set; } = null!;
    public UserRole Role { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public bool IsActive { get; set; }
}
