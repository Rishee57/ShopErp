using System.Windows.Input;
using ShopERP.Shared.Mvvm;

namespace ShopERP.ViewModels;

public sealed class LicenseViewModel : BaseViewModel
{
    private string _licenseKey = string.Empty;
    private string _status     = "Trial";

    public LicenseViewModel()
    {
        ActivateCommand = new RelayCommand(_ => Status = "Activated");
    }

    public ICommand ActivateCommand { get; }

    public string LicenseKey
    {
        get => _licenseKey;
        set => SetProperty(ref _licenseKey, value);
    }

    public string ExpiryDate => "31-Dec-2026";
    public string DeviceId   => Environment.MachineName.ToUpperInvariant();

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }
}
