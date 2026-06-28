using ShopERP.Shared.Mvvm;

namespace ShopERP.ViewModels.Navigation;

public interface INavigationService
{
    BaseViewModel Navigate(string destination);
}
