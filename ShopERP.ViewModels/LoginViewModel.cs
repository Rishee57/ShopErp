using System.Windows.Input;
using ShopERP.Application.DTOs.Users;
using ShopERP.Application.Interfaces;
using ShopERP.Shared.Mvvm;

namespace ShopERP.ViewModels;

/// <summary>
/// ViewModel for the LoginWindow — handles standard + Google OAuth authentication.
/// Raises <see cref="LoginSuccessful"/> on successful authentication so App.xaml.cs
/// can transition from LoginWindow to MainWindow.
/// </summary>
public sealed class LoginViewModel : BaseViewModel
{
    private readonly IUserService _userService;
    private readonly IGoogleAuthService _googleAuth;
    private readonly ISessionService _session;

    private string _username = string.Empty;
    private string _password = string.Empty;
    private bool _isPasswordVisible;
    private bool _rememberMe;
    private string _statusMessage = string.Empty;
    private string _statusColor = "Gray";
    private bool _isLoading;

    public LoginViewModel(IUserService userService, IGoogleAuthService googleAuth, ISessionService session)
    {
        _userService = userService;
        _googleAuth = googleAuth;
        _session = session;

        LoginCommand                   = new RelayCommand(async _ => await ExecuteLoginAsync(), _ => CanLogin);
        GoogleSignInCommand            = new RelayCommand(async _ => await ExecuteGoogleSignInAsync(), _ => !IsLoading);
        ForgotPasswordCommand          = new RelayCommand(_ => ExecuteForgotPassword());
        CreateAccountCommand           = new RelayCommand(_ => CreateAccountRequested?.Invoke(this, EventArgs.Empty));
        ExitCommand                    = new RelayCommand(_ => System.Windows.Application.Current.Shutdown());
        TogglePasswordVisibilityCommand = new RelayCommand(_ => IsPasswordVisible = !IsPasswordVisible);

        LoadRememberedUsername();
    }

    // ── Events ────────────────────────────────────────────────────────────────

    /// <summary>Raised when login succeeds; App.xaml.cs listens to close LoginWindow and show MainWindow.</summary>
    public event EventHandler? LoginSuccessful;

    /// <summary>Raised when user clicks "Create Account" to navigate to the registration window.</summary>
    public event EventHandler? CreateAccountRequested;

    /// <summary>Raised when user clicks "Forgot Password" to navigate to the reset window.</summary>
    public event EventHandler? ForgotPasswordRequested;

    // ── Properties ────────────────────────────────────────────────────────────

    public string Username
    {
        get => _username;
        set { if (SetProperty(ref _username, value)) ((RelayCommand)LoginCommand).RaiseCanExecuteChanged(); }
    }

    public string Password
    {
        get => _password;
        set { if (SetProperty(ref _password, value)) ((RelayCommand)LoginCommand).RaiseCanExecuteChanged(); }
    }

    public bool IsPasswordVisible
    {
        get => _isPasswordVisible;
        set => SetProperty(ref _isPasswordVisible, value);
    }

    public bool RememberMe
    {
        get => _rememberMe;
        set => SetProperty(ref _rememberMe, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    public string StatusColor
    {
        get => _statusColor;
        set => SetProperty(ref _statusColor, value);
    }

    public bool IsLoading
    {
        get => _isLoading;
        set
        {
            if (!SetProperty(ref _isLoading, value)) return;
            ((RelayCommand)LoginCommand).RaiseCanExecuteChanged();
            ((RelayCommand)GoogleSignInCommand).RaiseCanExecuteChanged();
        }
    }

    // ── Commands ──────────────────────────────────────────────────────────────

    public ICommand LoginCommand { get; }
    public ICommand GoogleSignInCommand { get; }
    public ICommand ForgotPasswordCommand { get; }
    public ICommand CreateAccountCommand { get; }
    public ICommand ExitCommand { get; }
    public ICommand TogglePasswordVisibilityCommand { get; }

    private bool CanLogin =>
        !IsLoading &&
        !string.IsNullOrWhiteSpace(Username) &&
        !string.IsNullOrWhiteSpace(Password);

    // ── Command Handlers ─────────────────────────────────────────────────────

    private async Task ExecuteLoginAsync()
    {
        IsLoading = true;
        StatusMessage = "Authenticating…";
        StatusColor = "#607D8B";

        try
        {
            var result = await _userService.AuthenticateAsync(Username.Trim(), Password);

            if (result.IsSuccess)
            {
                _session.SetCurrentUser(result.Value!);
                StatusMessage = $"Welcome, {result.Value!.FullName}!";
                StatusColor = "#4CAF50";
                SaveRememberedUsername();

                // Small delay so user sees the success message
                await Task.Delay(600);
                LoginSuccessful?.Invoke(this, EventArgs.Empty);
            }
            else
            {
                StatusMessage = result.Error;
                StatusColor = "#F44336";
                Password = string.Empty;
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Login failed: {ex.Message}";
            StatusColor = "#F44336";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task ExecuteGoogleSignInAsync()
    {
        IsLoading = true;
        StatusMessage = "Opening Google Sign-In…";
        StatusColor = "#1976D2";

        try
        {
            var result = await _googleAuth.SignInWithGoogleAsync();

            if (result.IsSuccess)
            {
                _session.SetCurrentUser(result.Value!);
                StatusMessage = $"Welcome, {result.Value!.FullName}!";
                StatusColor = "#4CAF50";

                await Task.Delay(600);
                LoginSuccessful?.Invoke(this, EventArgs.Empty);
            }
            else
            {
                StatusMessage = result.Error;
                StatusColor = "#F44336";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Google sign-in failed: {ex.Message}";
            StatusColor = "#F44336";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void ExecuteForgotPassword()
    {
        ForgotPasswordRequested?.Invoke(this, EventArgs.Empty);
    }

    // ── Remember Me ──────────────────────────────────────────────────────────

    private static readonly string RememberFilePath =
        System.IO.Path.Combine(AppContext.BaseDirectory, ".remember_user");

    private void LoadRememberedUsername()
    {
        try
        {
            if (!System.IO.File.Exists(RememberFilePath)) return;
            var saved = System.IO.File.ReadAllText(RememberFilePath).Trim();
            if (string.IsNullOrEmpty(saved)) return;
            Username = saved;
            RememberMe = true;
        }
        catch
        {
            // Non-critical — silently ignore
        }
    }

    private void SaveRememberedUsername()
    {
        try
        {
            if (RememberMe)
                System.IO.File.WriteAllText(RememberFilePath, Username);
            else if (System.IO.File.Exists(RememberFilePath))
                System.IO.File.Delete(RememberFilePath);
        }
        catch
        {
            // Non-critical — silently ignore
        }
    }
}
