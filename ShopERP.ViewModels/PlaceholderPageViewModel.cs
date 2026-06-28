using ShopERP.Shared.Mvvm;

namespace ShopERP.ViewModels;

public sealed class PlaceholderPageViewModel : BaseViewModel
{
    public PlaceholderPageViewModel(string title, string description)
    {
        Title       = title;
        Description = description;
    }

    public string Title       { get; }
    public string Description { get; }
}
