namespace ShopERP.Shared.Constants;

public static class AppConstants
{
    public const string AppName = "ShopERP";
    public const string DatabaseFileName = "ShopERP.db";
    public const string ConnectionString = $"Data Source={DatabaseFileName};Cache=Shared;Mode=ReadWriteCreate";

    public static class Roles
    {
        public const string Admin = "Admin";
        public const string Manager = "Manager";
        public const string Staff = "Staff";
        public const string Cashier = "Cashier";
    }

    public static class Navigation
    {
        public const string Dashboard = "Dashboard";
        public const string Billing = "Billing";
        public const string Products = "Products";
        public const string Inventory = "Inventory";
        public const string Customers = "Customers";
        public const string Suppliers = "Suppliers";
        public const string Reports = "Reports";
        public const string Gst = "GST";
        public const string Settings = "Settings";
        public const string License = "License";
        public const string BackupSettings = "BackupSettings";
    }

    /// <summary>
    /// Google OAuth 2.0 configuration.
    /// Replace ClientId and ClientSecret with your Google Cloud Console credentials.
    /// Project: shop-erp-500117
    /// </summary>
    public static class Google
    {
        // TODO: Create OAuth 2.0 Desktop Client credentials in Google Cloud Console
        // Project → APIs & Services → Credentials → Create Credentials → OAuth client ID → Desktop app
        // Replace these placeholders with your actual credentials (or use environment variables)
        public const string ClientId = "YOUR_CLIENT_ID.apps.googleusercontent.com";
        public const string ClientSecret = "YOUR_CLIENT_SECRET";
        public const string RedirectUri = "http://localhost:8890/authorize/";
        public const string DriveBackupFolderName = "ShopERP_Backups";

        /// <summary>Service account email for server-side Drive operations.</summary>
        public const string ServiceAccountEmail = "YOUR_SERVICE_ACCOUNT@your-project.iam.gserviceaccount.com";
    }

    public static class Backup
    {
        public const string TempBackupDir = "Backups";
        public const int DefaultRetentionCount = 5;
    }
}
