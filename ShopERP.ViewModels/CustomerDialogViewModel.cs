using System;
using System.Windows.Input;
using ShopERP.Application.DTOs;
using ShopERP.Shared.Mvvm;

namespace ShopERP.ViewModels;

public sealed class CustomerDialogViewModel : BaseViewModel
{
    public event Action<bool>? RequestClose;

    public bool IsEditMode { get; }
    public bool Confirmed  { get; private set; }

    public CustomerDialogViewModel(CustomerDto? existing = null)
    {
        IsEditMode = existing is not null;

        if (existing is not null)
        {
            CustomerCode = existing.CustomerCode;
            FullName     = existing.FullName;
            Phone        = existing.Phone ?? string.Empty;
            Email        = existing.Email ?? string.Empty;
            GstNumber    = existing.GstNumber ?? string.Empty;
            Address      = existing.Address ?? string.Empty;
            City         = existing.City ?? string.Empty;
            State        = existing.State ?? string.Empty;
            CreditLimit  = existing.CreditLimit;
            Status       = existing.Status;
        }

        SaveCommand   = new RelayCommand(_ => Save());
        CancelCommand = new RelayCommand(_ => RequestClose?.Invoke(false));
    }

    // ── Form fields ───────────────────────────────────────────────────────────

    private string _customerCode = string.Empty;
    public string CustomerCode
    {
        get => _customerCode;
        set { if (SetProperty(ref _customerCode, value)) ClearError(nameof(CustomerCode)); }
    }

    private string _fullName = string.Empty;
    public string FullName
    {
        get => _fullName;
        set { if (SetProperty(ref _fullName, value)) ClearError(nameof(FullName)); }
    }

    private string _phone = string.Empty;
    public string Phone
    {
        get => _phone;
        set => SetProperty(ref _phone, value);
    }

    private string _email = string.Empty;
    public string Email
    {
        get => _email;
        set => SetProperty(ref _email, value);
    }

    private string _gstNumber = string.Empty;
    public string GstNumber
    {
        get => _gstNumber;
        set => SetProperty(ref _gstNumber, value);
    }

    private string _address = string.Empty;
    public string Address
    {
        get => _address;
        set => SetProperty(ref _address, value);
    }

    private string _city = string.Empty;
    public string City
    {
        get => _city;
        set => SetProperty(ref _city, value);
    }

    private string _state = string.Empty;
    public string State
    {
        get => _state;
        set => SetProperty(ref _state, value);
    }

    private decimal _creditLimit;
    public decimal CreditLimit
    {
        get => _creditLimit;
        set => SetProperty(ref _creditLimit, value);
    }

    private string _status = "Active";
    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    // Validation error
    private string _validationError = string.Empty;
    public string ValidationError
    {
        get => _validationError;
        set => SetProperty(ref _validationError, value);
    }

    public bool HasError => !string.IsNullOrEmpty(ValidationError);

    public string[] StatusOptions { get; } = ["Active", "Inactive", "Blocked"];

    // ── Commands ──────────────────────────────────────────────────────────────

    public ICommand SaveCommand   { get; }
    public ICommand CancelCommand { get; }

    private void Save()
    {
        if (string.IsNullOrWhiteSpace(CustomerCode))
        {
            ValidationError = "Customer Code is required.";
            return;
        }
        if (string.IsNullOrWhiteSpace(FullName))
        {
            ValidationError = "Full Name is required.";
            return;
        }
        if (!string.IsNullOrWhiteSpace(Email) && !Email.Contains('@'))
        {
            ValidationError = "Email address is not valid.";
            return;
        }
        ValidationError = string.Empty;
        Confirmed = true;
        RequestClose?.Invoke(true);
    }

    private void ClearError(string _) => ValidationError = string.Empty;
}
