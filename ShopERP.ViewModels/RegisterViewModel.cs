using System.Collections.ObjectModel;
using System.Windows.Input;
using ShopERP.Application.DTOs.Users;
using ShopERP.Application.Interfaces;
using ShopERP.Shared.Mvvm;

namespace ShopERP.ViewModels;

/// <summary>
/// ViewModel for the RegisterWindow — handles new user self-registration.
/// Raises <see cref="RegistrationSuccessful"/> on success so App.xaml.cs
/// can transition back to LoginWindow.
/// </summary>
public sealed class RegisterViewModel : BaseViewModel
{
    private readonly IUserService _userService;

    private string _username = string.Empty;
    private string _fullName = string.Empty;
    private string _email = string.Empty;
    private string _phone = string.Empty;
    private string _password = string.Empty;
    private string _confirmPassword = string.Empty;
    private string _selectedSecurityQuestion = string.Empty;
    private string _securityAnswer = string.Empty;
    private string _statusMessage = string.Empty;
    private string _statusColor = "Gray";
    private bool _isLoading;

    public RegisterViewModel(IUserService userService)
    {
        _userService = userService;

        RegisterCommand     = new RelayCommand(async _ => await ExecuteRegisterAsync(), _ => CanRegister);
        BackToLoginCommand  = new RelayCommand(_ => BackToLoginRequested?.Invoke(this, EventArgs.Empty));
    }

    // ── Events ────────────────────────────────────────────────────────────────

    /// <summary>Raised on successful registration so the app can return to the login screen.</summary>
    public event EventHandler? RegistrationSuccessful;

    /// <summary>Raised when the user clicks "Back to Login".</summary>
    public event EventHandler? BackToLoginRequested;

    // ── Properties ────────────────────────────────────────────────────────────

    public string Username
    {
        get => _username;
        set { if (SetProperty(ref _username, value)) RefreshCanRegister(); }
    }

    public string FullName
    {
        get => _fullName;
        set { if (SetProperty(ref _fullName, value)) RefreshCanRegister(); }
    }

    public string Email
    {
        get => _email;
        set => SetProperty(ref _email, value);
    }

    public string Phone
    {
        get => _phone;
        set => SetProperty(ref _phone, value);
    }

    public string Password
    {
        get => _password;
        set { if (SetProperty(ref _password, value)) RefreshCanRegister(); }
    }

    public string ConfirmPassword
    {
        get => _confirmPassword;
        set { if (SetProperty(ref _confirmPassword, value)) RefreshCanRegister(); }
    }

    public string SelectedSecurityQuestion
    {
        get => _selectedSecurityQuestion;
        set { if (SetProperty(ref _selectedSecurityQuestion, value)) RefreshCanRegister(); }
    }

    public string SecurityAnswer
    {
        get => _securityAnswer;
        set { if (SetProperty(ref _securityAnswer, value)) RefreshCanRegister(); }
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
            RefreshCanRegister();
        }
    }

    // ── Security Questions ────────────────────────────────────────────────────

    public static ReadOnlyCollection<string> SecurityQuestions { get; } = new List<string>
    {
        "What is your mother's maiden name?",
        "What was the name of your first pet?",
        "What city were you born in?",
        "What is your favorite book?",
        "What was the name of your first school?"
    }.AsReadOnly();

    // ── Commands ──────────────────────────────────────────────────────────────

    public ICommand RegisterCommand { get; }
    public ICommand BackToLoginCommand { get; }

    private bool CanRegister =>
        !IsLoading &&
        !string.IsNullOrWhiteSpace(Username) &&
        !string.IsNullOrWhiteSpace(FullName) &&
        !string.IsNullOrWhiteSpace(Password) &&
        !string.IsNullOrWhiteSpace(ConfirmPassword) &&
        !string.IsNullOrWhiteSpace(SelectedSecurityQuestion) &&
        !string.IsNullOrWhiteSpace(SecurityAnswer);

    private void RefreshCanRegister() => ((RelayCommand)RegisterCommand).RaiseCanExecuteChanged();

    // ── Command Handler ──────────────────────────────────────────────────────

    private async Task ExecuteRegisterAsync()
    {
        IsLoading = true;
        StatusMessage = "Creating your account…";
        StatusColor = "#607D8B";

        try
        {
            var dto = new RegisterUserDto
            {
                Username         = Username.Trim(),
                FullName         = FullName.Trim(),
                Email            = string.IsNullOrWhiteSpace(Email) ? null : Email.Trim(),
                Phone            = string.IsNullOrWhiteSpace(Phone) ? null : Phone.Trim(),
                Password         = Password,
                ConfirmPassword  = ConfirmPassword,
                SecurityQuestion = SelectedSecurityQuestion,
                SecurityAnswer   = SecurityAnswer.Trim(),
            };

            var result = await _userService.RegisterUserAsync(dto);

            if (result.IsSuccess)
            {
                StatusMessage = "Account created successfully! Redirecting to login…";
                StatusColor = "#4CAF50";

                await Task.Delay(1200);
                RegistrationSuccessful?.Invoke(this, EventArgs.Empty);
            }
            else
            {
                StatusMessage = result.Error;
                StatusColor = "#F44336";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Registration failed: {ex.Message}";
            StatusColor = "#F44336";
        }
        finally
        {
            IsLoading = false;
        }
    }
}
