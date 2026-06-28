using System.Diagnostics;

namespace ShopERP.Services;

public sealed class LoggingService : ILoggingService
{
    public void LogInfo(string message)
    {
        Debug.WriteLine($"[ShopERP] {DateTime.Now:O} {message}");
    }
}
