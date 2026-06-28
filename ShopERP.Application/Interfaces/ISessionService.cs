using ShopERP.Application.DTOs.Users;

namespace ShopERP.Application.Interfaces;

/// <summary>
/// Singleton service holding the currently authenticated user session.
/// Injected into ViewModels that need user context.
/// </summary>
public interface ISessionService
{
    /// <summary>The currently logged-in user, or null if not authenticated.</summary>
    UserDto? CurrentUser { get; }

    /// <summary>Sets the current user after successful authentication.</summary>
    void SetCurrentUser(UserDto user);

    /// <summary>Clears the session (logout).</summary>
    void ClearSession();

    /// <summary>Whether a user is currently authenticated.</summary>
    bool IsLoggedIn { get; }

    /// <summary>Convenience accessor for the current user's ID. Returns 0 if not logged in.</summary>
    int CurrentUserId => CurrentUser?.Id ?? 0;
}
