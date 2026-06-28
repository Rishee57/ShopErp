namespace ShopERP.Services;

public interface ISqliteService
{
    Task InitializeAsync(CancellationToken cancellationToken = default);
}
