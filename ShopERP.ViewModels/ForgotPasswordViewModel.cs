using System.Windows.Input;
using ShopERP.Application.DTOs.Users;
using ShopERP.Application.Interfaces;
using ShopERP.Shared.Mvvm;

namespace ShopERP.ViewModels;

/// <summary>
/// ViewModel for the ForgotPasswordWindow — multi-step password reset via security question.
/// Step 1: Enter username → Step 2: Answer security question → Step 3: Set new password.
/// </summary>
public sealed class ForgotPasswordViewModel : BaseViewModel
{
    private readonly IUserService _userService;

    private int _currentStep = 1;
    private string _username = string.Empty;
    private string _securityQuestion = string.Empty;
    private string _securityAnswer = string.Empty;
    private string _newPassword = string.Empty;
    private string _confirmNewPassword = string.Empty;
    private string _statusMessage = string.Empty;
    private string _statusColor = "Gray";
    private bool _isLoading;

    public ForgotPasswordViewModel(IUserService userService)
    {
        _userService = userService;

        FindAccountCommand    = new RelayCommand(async _ => await ExecuteFindAccountAsync(), _ => CanFindAccount);
        VerifyAnswerCommand   = new RelayCommand(async _ => await ExecuteVerifyAndResetAsync(), _ => CanVerifyAnswer);
        BackToLoginCommand    = new RelayCommand(_ => BackToLoginRequested?.Invoke(this, EventArgs.Empty));
    }

    // ── Events ────────────────────────────────────────────────────────────────

    /// <summary>Raised when the password reset is complete so the app can return to login.</summary>
    public event EventHandler? PasswordResetSuccessful;

    /// <summary>Raised when the user clicks "Back to Login".</summary>
    public event EventHandler? BackToLoginRequested;

    // ── Properties ────────────────────────────────────────────────────────────

    public int CurrentStep
    {
        get => _currentStep;
        private set => SetProperty(ref _currentStep, value);
    }

    public string Username
    {
        get => _username;
        set { if (SetProperty(ref _username, value)) ((RelayCommand)FindAccountCommand).RaiseCanExecuteChanged(); }
    }

    public string SecurityQuestion
    {
        get => _securityQuestion;
        private set => SetProperty(ref _securityQuestion, value);
    }

    public string SecurityAnswer
    {
        get => _securityAnswer;
        set { if (SetProperty(ref _securityAnswer, value)) ((RelayCommand)VerifyAnswerCommand).RaiseCanExecuteChanged(); }
    }

    public string NewPassword
    {
        get => _newPassword;
        set { if (SetProperty(ref _newPassword, value)) ((RelayCommand)VerifyAnswerCommand).RaiseCanExecuteChanged(); }
    }

    public string ConfirmNewPassword
    {
        get => _confirmNewPassword;
        set { if (SetProperty(ref _confirmNewPassword, value)) ((RelayCommand)VerifyAnswerCommand).RaiseCanExecuteChanged(); }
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
            ((RelayCommand)FindAccountCommand).RaiseCanExecuteChanged();
            ((RelayCommand)VerifyAnswerCommand).RaiseCanExecuteChanged();
        }
    }

    // ── Commands ──────────────────────────────────────────────────────────────

    public ICommand FindAccountCommand { get; }
    public ICommand VerifyAnswerCommand { get; }
    public ICommand BackToLoginCommand { get; }

    private bool CanFindAccount =>
        !IsLoading && !string.IsNullOrWhiteSpace(Username);

    private bool CanVerifyAnswer =>
        !IsLoading &&
        !string.IsNullOrWhiteSpace(SecurityAnswer) &&
        !string.IsNullOrWhiteSpace(NewPassword) &&
        !string.IsNullOrWhiteSpace(ConfirmNewPassword);

    // ── Step 1: Find Account ─────────────────────────────────────────────────

    private async Task ExecuteFindAccountAsync()
    {
        IsLoading = true;
        StatusMessage = "Finding your account…";
        StatusColor = "#607D8B";

        try
        {
            var result = await _userService.GetSecurityQuestionAsync(Username.Trim());

            if (result.IsSuccess)
            {
                SecurityQuestion = result.Value!;
                CurrentStep = 2;
                StatusMessage = string.Empty;
            }
            else
            {
                StatusMessage = result.Error;
                StatusColor = "#F44336";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
            StatusColor = "#F44336";
        }
        finally
        {
            IsLoading = false;
        }
    }

    // ── Step 2 + 3: Verify Answer & Reset Password ──────────────────────────

    private async Task ExecuteVerifyAndResetAsync()
    {
        IsLoading = true;
        StatusMessage = "Resetting your password…";
        StatusColor = "#607D8B";

        try
        {
            var dto = new ResetPasswordDto
            {
                Username           = Username.Trim(),
                SecurityAnswer     = SecurityAnswer.Trim(),
                NewPassword        = NewPassword,
                ConfirmNewPassword = ConfirmNewPassword,
            };

            var result = await _userService.ResetPasswordAsync(dto);

            if (result.IsSuccess)
            {
                CurrentStep = 3;
                StatusMessage = "Password reset successful! Redirecting to login…";
                StatusColor = "#4CAF50";

                await Task.Delay(1500);
                PasswordResetSuccessful?.Invoke(this, EventArgs.Empty);
            }
            else
            {
                StatusMessage = result.Error;
                StatusColor = "#F44336";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
            StatusColor = "#F44336";
        }
        finally
        {
            IsLoading = false;
        }
    }
}
