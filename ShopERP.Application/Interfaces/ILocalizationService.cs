using System.ComponentModel;
using System.Globalization;

namespace ShopERP.Application.Interfaces;

public interface ILocalizationService : INotifyPropertyChanged
{
    CultureInfo CurrentCulture { get; }
    string this[string key] { get; }
    void Initialize();
    void SetCulture(string? languageCode, bool shouldPersist = true);
}
