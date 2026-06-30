using ShopERP.Domain.Entities;

namespace ShopERP.Domain.Interfaces.Repositories;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<User?> GetByUsernameAsync(string username, CancellationToken ct = default);
    Task<User?> GetByEmailAsync(string email, CancellationToken ct = default);
    Task<User?> GetByGoogleUserIdAsync(string googleUserId, CancellationToken ct = default);
    Task<IReadOnlyList<User>> GetAllAsync(CancellationToken ct = default);
    Task<IReadOnlyList<User>> GetActiveUsersAsync(CancellationToken ct = default);
    Task<int> CreateAsync(User user, CancellationToken ct = default);
    Task<bool> UpdateAsync(User user, CancellationToken ct = default);
    Task<bool> DeactivateAsync(int id, CancellationToken ct = default);
    Task<bool> UsernameExistsAsync(string username, CancellationToken ct = default);
    Task<bool> UpdateLastLoginAsync(int userId, CancellationToken ct = default);
    Task<bool> EmailExistsAsync(string email, CancellationToken ct = default);
    Task<bool> UpdatePasswordAsync(int userId, string newPasswordHash, CancellationToken ct = default);
    Task<string?> GetSecurityQuestionByUsernameAsync(string username, CancellationToken ct = default);
    Task<User?> GetByUsernameIncludeInactiveAsync(string username, CancellationToken ct = default);
}
