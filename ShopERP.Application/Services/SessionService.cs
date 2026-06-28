using ShopERP.Application.DTOs.Users;
using ShopERP.Application.Interfaces;

namespace ShopERP.Application.Services;

/// <summary>
/// Singleton service that holds the currently authenticated user for the app session.
/// </summary>
public sealed class SessionService : ISessionService
{
    public UserDto? CurrentUser { get; private set; }
    public bool IsLoggedIn => CurrentUser is not null;

    public void SetCurrentUser(UserDto user) => CurrentUser = user;
    public void ClearSession() => CurrentUser = null;
}
