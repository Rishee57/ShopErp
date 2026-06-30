using ShopERP.Application.DTOs.Users;
using ShopERP.Shared.Patterns;

namespace ShopERP.Application.Interfaces;

public interface IUserService
{
    Task<Result<IReadOnlyList<UserDto>>> GetAllUsersAsync(CancellationToken ct = default);
    Task<Result<UserDto>> GetUserByIdAsync(int id, CancellationToken ct = default);
    Task<Result<UserDto>> AuthenticateAsync(string username, string password, CancellationToken ct = default);
    Task<Result<int>> CreateUserAsync(CreateUserDto dto, CancellationToken ct = default);
    Task<Result> UpdateUserAsync(UserDto dto, CancellationToken ct = default);
    Task<Result> DeactivateUserAsync(int id, CancellationToken ct = default);
    Task<Result<int>> RegisterUserAsync(RegisterUserDto dto, CancellationToken ct = default);
    Task<Result<string>> GetSecurityQuestionAsync(string username, CancellationToken ct = default);
    Task<Result> ResetPasswordAsync(ResetPasswordDto dto, CancellationToken ct = default);
}

