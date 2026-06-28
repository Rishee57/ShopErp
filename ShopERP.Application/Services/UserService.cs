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

    // ── Helpers ──────────────────────────────────────────────────────────────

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
