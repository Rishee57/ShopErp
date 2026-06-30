using ShopERP.Application.DTOs.Users;
using ShopERP.Application.Interfaces;
using ShopERP.Domain.Entities;
using ShopERP.Domain.Interfaces.Repositories;
using ShopERP.Shared.Patterns;
using Microsoft.Extensions.Logging;

namespace ShopERP.Application.Services;

public sealed class UserService : IUserService
{
    private readonly IUserRepository _userRepo;
    private readonly ILogger<UserService> _logger;

    public UserService(IUserRepository userRepo, ILogger<UserService> logger)
    {
        _userRepo = userRepo;
        _logger = logger;
    }

    public async Task<Result<IReadOnlyList<UserDto>>> GetAllUsersAsync(CancellationToken ct = default)
    {
        try
        {
            var users = await _userRepo.GetAllAsync(ct);
            return Result<IReadOnlyList<UserDto>>.Success(users.Select(MapToDto).ToList().AsReadOnly());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve all users.");
            return Result<IReadOnlyList<UserDto>>.Failure("Failed to load users.");
        }
    }

    public async Task<Result<UserDto>> GetUserByIdAsync(int id, CancellationToken ct = default)
    {
        try
        {
            var user = await _userRepo.GetByIdAsync(id, ct);
            return user is null
                ? Result<UserDto>.Failure($"User with ID {id} not found.")
                : Result<UserDto>.Success(MapToDto(user));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get user {UserId}.", id);
            return Result<UserDto>.Failure("Failed to retrieve user.");
        }
    }

    public async Task<Result<UserDto>> AuthenticateAsync(
        string username, string password, CancellationToken ct = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
                return Result<UserDto>.Failure("Username and password are required.");

            var user = await _userRepo.GetByUsernameAsync(username.Trim(), ct);
            if (user is null)
                return Result<UserDto>.Failure("Invalid username or password.");

            if (!VerifyPassword(password, user.PasswordHash))
                return Result<UserDto>.Failure("Invalid username or password.");

            // Update last login timestamp
            await _userRepo.UpdateLastLoginAsync(user.Id, ct);

            return Result<UserDto>.Success(MapToDto(user));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Authentication failed for '{Username}'.", username);
            return Result<UserDto>.Failure("Authentication failed.");
        }
    }

    public async Task<Result<int>> CreateUserAsync(CreateUserDto dto, CancellationToken ct = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(dto.Username))
                return Result<int>.Failure("Username is required.");

            if (await _userRepo.UsernameExistsAsync(dto.Username, ct))
                return Result<int>.Failure($"Username '{dto.Username}' is already taken.");

            var user = new User
            {
                Username = dto.Username.Trim(),
                FullName = dto.FullName.Trim(),
                Email = dto.Email?.Trim(),
                Phone = dto.Phone?.Trim(),
                PasswordHash = HashPassword(dto.Password),
                Role = dto.Role,
                IsActive = true
            };

            var id = await _userRepo.CreateAsync(user, ct);
            _logger.LogInformation("Created user '{Username}' (ID={Id}).", user.Username, id);
            return Result<int>.Success(id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create user '{Username}'.", dto.Username);
            return Result<int>.Failure("Failed to create user.");
        }
    }

    public async Task<Result> UpdateUserAsync(UserDto dto, CancellationToken ct = default)
    {
        try
        {
            var user = new User
            {
                Id = dto.Id, FullName = dto.FullName,
                Email = dto.Email, Phone = dto.Phone,
                Role = dto.Role, IsActive = dto.IsActive
            };
            var updated = await _userRepo.UpdateAsync(user, ct);
            return updated ? Result.Success() : Result.Failure("User not found.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update user {UserId}.", dto.Id);
            return Result.Failure("Failed to update user.");
        }
    }

    public async Task<Result> DeactivateUserAsync(int id, CancellationToken ct = default)
    {
        try
        {
            var ok = await _userRepo.DeactivateAsync(id, ct);
            return ok ? Result.Success() : Result.Failure("User not found.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to deactivate user {UserId}.", id);
            return Result.Failure("Failed to deactivate user.");
        }
    }

    // ── Registration ──────────────────────────────────────────────────────

    public async Task<Result<int>> RegisterUserAsync(RegisterUserDto dto, CancellationToken ct = default)
    {
        try
        {
            // ── Validate inputs ──────────────────────────────────────────
            if (string.IsNullOrWhiteSpace(dto.Username))
                return Result<int>.Failure("Username is required.");
            if (string.IsNullOrWhiteSpace(dto.FullName))
                return Result<int>.Failure("Full name is required.");
            if (string.IsNullOrWhiteSpace(dto.Password))
                return Result<int>.Failure("Password is required.");
            if (dto.Password.Length < 6)
                return Result<int>.Failure("Password must be at least 6 characters.");
            if (dto.Password != dto.ConfirmPassword)
                return Result<int>.Failure("Passwords do not match.");
            if (string.IsNullOrWhiteSpace(dto.SecurityQuestion))
                return Result<int>.Failure("Security question is required.");
            if (string.IsNullOrWhiteSpace(dto.SecurityAnswer))
                return Result<int>.Failure("Security answer is required.");

            // ── Uniqueness checks ────────────────────────────────────────
            if (await _userRepo.UsernameExistsAsync(dto.Username.Trim(), ct))
                return Result<int>.Failure($"Username '{dto.Username.Trim()}' is already taken.");

            if (!string.IsNullOrWhiteSpace(dto.Email) &&
                await _userRepo.EmailExistsAsync(dto.Email.Trim(), ct))
                return Result<int>.Failure("This email address is already registered.");

            // ── Create user entity ───────────────────────────────────────
            var user = new User
            {
                Username           = dto.Username.Trim(),
                FullName           = dto.FullName.Trim(),
                Email              = dto.Email?.Trim(),
                Phone              = dto.Phone?.Trim(),
                PasswordHash       = HashPassword(dto.Password),
                Role               = Domain.Enums.UserRole.Staff,
                IsActive           = true,
                SecurityQuestion   = dto.SecurityQuestion,
                SecurityAnswerHash = HashPassword(dto.SecurityAnswer.Trim().ToLowerInvariant()),
            };

            var id = await _userRepo.CreateAsync(user, ct);
            _logger.LogInformation("Registered new user '{Username}' (ID={Id}).", user.Username, id);
            return Result<int>.Success(id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Registration failed for '{Username}'.", dto.Username);
            return Result<int>.Failure("Registration failed. Please try again.");
        }
    }

    // ── Forgot Password ─────────────────────────────────────────────────

    public async Task<Result<string>> GetSecurityQuestionAsync(string username, CancellationToken ct = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(username))
                return Result<string>.Failure("Username is required.");

            var question = await _userRepo.GetSecurityQuestionByUsernameAsync(username.Trim(), ct);
            if (string.IsNullOrWhiteSpace(question))
                return Result<string>.Failure("Account not found or no security question configured.");

            return Result<string>.Success(question);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve security question for '{Username}'.", username);
            return Result<string>.Failure("Failed to retrieve security question.");
        }
    }

    public async Task<Result> ResetPasswordAsync(ResetPasswordDto dto, CancellationToken ct = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(dto.Username))
                return Result.Failure("Username is required.");
            if (string.IsNullOrWhiteSpace(dto.SecurityAnswer))
                return Result.Failure("Security answer is required.");
            if (string.IsNullOrWhiteSpace(dto.NewPassword))
                return Result.Failure("New password is required.");
            if (dto.NewPassword.Length < 6)
                return Result.Failure("Password must be at least 6 characters.");
            if (dto.NewPassword != dto.ConfirmNewPassword)
                return Result.Failure("Passwords do not match.");

            var user = await _userRepo.GetByUsernameIncludeInactiveAsync(dto.Username.Trim(), ct);
            if (user is null)
                return Result.Failure("Account not found.");

            if (string.IsNullOrWhiteSpace(user.SecurityAnswerHash))
                return Result.Failure("No security question configured for this account.");

            // Verify the security answer
            if (!VerifyPassword(dto.SecurityAnswer.Trim().ToLowerInvariant(), user.SecurityAnswerHash))
                return Result.Failure("Incorrect security answer.");

            // Update password
            var newHash = HashPassword(dto.NewPassword);
            var updated = await _userRepo.UpdatePasswordAsync(user.Id, newHash, ct);
            if (!updated)
                return Result.Failure("Failed to update password.");

            _logger.LogInformation("Password reset successful for user '{Username}'.", dto.Username);
            return Result.Success();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Password reset failed for '{Username}'.", dto.Username);
            return Result.Failure("Password reset failed. Please try again.");
        }
    }

    // ── Helpers ──────────────────────────────────────────────────────────

    private static UserDto MapToDto(User u) => new()
    {
        Id = u.Id, Username = u.Username, FullName = u.FullName,
        Email = u.Email, Phone = u.Phone, Role = u.Role, IsActive = u.IsActive
    };

    /// <summary>Hashes a password using BCrypt (work factor 11).</summary>
    private static string HashPassword(string password) =>
        BCrypt.Net.BCrypt.HashPassword(password, workFactor: 11);

    /// <summary>
    /// Verifies a password against a stored hash.
    /// Supports both BCrypt ($2a$ prefix) and legacy SHA-256 (Base64) hashes for backward compatibility.
    /// </summary>
    private static bool VerifyPassword(string input, string storedHash)
    {
        // BCrypt hashes start with $2a$, $2b$, or $2y$
        if (storedHash.StartsWith("$2"))
            return BCrypt.Net.BCrypt.Verify(input, storedHash);

        // Legacy SHA-256 fallback for pre-existing users
        var sha256Hash = Convert.ToBase64String(
            System.Security.Cryptography.SHA256.HashData(
                System.Text.Encoding.UTF8.GetBytes(input)));
        return sha256Hash == storedHash;
    }
}
