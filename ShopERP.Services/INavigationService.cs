using ShopERP.Helpers;

namespace ShopERP.Services;

public interface INavigationService
{
    BaseViewModel Navigate(string destination);
}
