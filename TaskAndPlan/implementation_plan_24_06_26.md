# Complete ShopERP Login Module — Remaining Implementation

> **Context**: Continuing from [previous conversation](file:///c:/Users/Rittwik%20Hazra/.gemini/antigravity-ide/brain/fa37cefc-5e59-47e7-b4bf-99ca3dac3f84/implementation_plan.md) which completed **Phase 1 (Domain)** and **partial Phase 2** (migrations + UserRepository). This plan covers all remaining work.

---

## Already Completed ✅

| Phase | Items Done |
|:------|:-----------|
| 1 — Domain Entities | `User.cs` (Google fields), `GoogleAccount.cs`, `BackupHistory.cs`, `BackupSettings.cs` |
| 1 — Domain Enums | `BackupStatus.cs`, `BackupFrequency.cs` |
| 1 — Domain Interfaces | `IGoogleAccountRepository.cs`, `IBackupHistoryRepository.cs`, `IBackupSettingsRepository.cs`, `IUserRepository.cs` (updated) |
| 2 — Infrastructure DB | `DatabaseInitializer.cs` migrations 007–011 |
| 2 — Infrastructure Repos | `UserRepository.cs` (GetByEmail, GetByGoogleUserId, UpdateLastLogin, Map updated) |

---

## User Review Required

> [!WARNING]
> **Breaking Change — App Startup Flow**: The app will show `LoginWindow` on startup instead of `MainWindow`. Users must authenticate before accessing the ERP shell.

> [!IMPORTANT]
> **NuGet Packages Required**: This will add `BCrypt.Net-Next`, `Google.Apis.Auth`, `Google.Apis.Drive.v3`, and `Google.Apis.Oauth2.v2` packages. These require internet access for `dotnet restore`.

> [!IMPORTANT]
> **Google Cloud Setup**: The Google OAuth/Drive features require a Google Cloud project with OAuth 2.0 credentials. Placeholder constants will be used — you must replace `ClientId`/`ClientSecret` in `AppConstants.cs` with real values before testing Google Sign-In.

---

## Open Questions

> [!IMPORTANT]
> **Password Backward Compatibility**: The seeded admin user uses BCrypt hash. The `UserService.AuthenticateAsync` upgrade will use BCrypt for verification. Should existing SHA-256 passwords (if any users were created with the old code) be auto-migrated on login? **Recommendation**: Yes — try BCrypt first, fallback to SHA-256, then re-hash with BCrypt on successful fallback.

---

## Proposed Changes

### Phase 2 (Remaining): Infrastructure Repositories + DI

#### [NEW] [GoogleAccountRepository.cs](file:///d:/myProject/Shop/ShopERP.Infrastructure/Repositories/GoogleAccountRepository.cs)
- Implements `IGoogleAccountRepository` using `IConnectionFactory` + `ILogger` pattern
- CRUD for Google account records: `GetByUserIdAsync`, `GetByGoogleUserIdAsync`, `CreateAsync`, `UpdateRefreshTokenAsync`, `UpdateLastUsedAsync`, `DisconnectAsync`

#### [NEW] [BackupHistoryRepository.cs](file:///d:/myProject/Shop/ShopERP.Infrastructure/Repositories/BackupHistoryRepository.cs)
- Implements `IBackupHistoryRepository`
- Methods: `GetByUserIdAsync` (ordered by date desc), `GetLatestAsync`, `CreateAsync`, `UpdateStatusAsync`

#### [NEW] [BackupSettingsRepository.cs](file:///d:/myProject/Shop/ShopERP.Infrastructure/Repositories/BackupSettingsRepository.cs)
- Implements `IBackupSettingsRepository`
- Methods: `GetByUserIdAsync`, `CreateOrUpdateAsync` (INSERT OR REPLACE)

#### [MODIFY] [ServiceCollectionExtensions.cs](file:///d:/myProject/Shop/ShopERP.Infrastructure/Bootstrap/ServiceCollectionExtensions.cs)
- Register: `IGoogleAccountRepository → GoogleAccountRepository`
- Register: `IBackupHistoryRepository → BackupHistoryRepository`
- Register: `IBackupSettingsRepository → BackupSettingsRepository`

---

### Phase 3: Application Layer — Service Interfaces, Implementations, DTOs

#### [NEW] `ShopERP.Application/Interfaces/IGoogleAuthService.cs`
```csharp
Task<Result<GoogleUserInfoDto>> SignInWithGoogleAsync(CancellationToken ct = default);
Task<Result> DisconnectGoogleAccountAsync(int userId, CancellationToken ct = default);
Task<Result<string>> GetAccessTokenAsync(int userId, CancellationToken ct = default);
bool IsGoogleAccountConnected(int userId);
```

#### [NEW] `ShopERP.Application/Interfaces/IGoogleDriveBackupService.cs`
```csharp
Task<Result> UploadBackupAsync(string filePath, int userId, IProgress<double>? progress = null, CancellationToken ct = default);
Task<Result<IReadOnlyList<BackupFileInfoDto>>> ListBackupsAsync(int userId, CancellationToken ct = default);
Task<Result> DownloadBackupAsync(string driveFileId, string destinationPath, IProgress<double>? progress = null, CancellationToken ct = default);
Task<Result> DeleteOldBackupsAsync(int userId, int keepCount, CancellationToken ct = default);
```

#### [NEW] `ShopERP.Application/Interfaces/IBackupService.cs`
```csharp
Task<Result> BackupNowAsync(int userId, IProgress<double>? progress = null, CancellationToken ct = default);
Task<Result<BackupSettingsDto>> GetSettingsAsync(int userId, CancellationToken ct = default);
Task<Result> UpdateSettingsAsync(int userId, BackupSettingsDto settings, CancellationToken ct = default);
Task<Result<IReadOnlyList<BackupHistory>>> GetHistoryAsync(int userId, CancellationToken ct = default);
```

#### [NEW] `ShopERP.Application/Interfaces/IRestoreService.cs`
```csharp
Task<Result> RestoreFromBackupAsync(string driveFileId, int userId, IProgress<double>? progress = null, CancellationToken ct = default);
Task<Result<IReadOnlyList<BackupFileInfoDto>>> GetAvailableBackupsAsync(int userId, CancellationToken ct = default);
```

#### [NEW] `ShopERP.Application/Interfaces/ISessionService.cs`
```csharp
UserDto? CurrentUser { get; }
void SetCurrentUser(UserDto user);
void ClearSession();
bool IsLoggedIn { get; }
```

#### [NEW] `ShopERP.Application/Services/GoogleAuthService.cs`
- OAuth 2.0 Authorization Code Flow via system browser
- Localhost redirect callback listener
- Token exchange and Google profile retrieval
- Auto-creates/links ShopERP user
- DPAPI-encrypted refresh token storage

#### [NEW] `ShopERP.Application/Services/GoogleDriveBackupService.cs`
- Google Drive API v3 operations
- Creates `ShopERP_Backups` folder
- Upload/download/list/delete backup files
- Progress reporting

#### [NEW] `ShopERP.Application/Services/BackupService.cs`
- SQLite database copy + AES-256 encryption
- Coordinates with GoogleDriveBackupService for upload
- Records history in BackupHistory table
- Scheduling logic

#### [NEW] `ShopERP.Application/Services/RestoreService.cs`
- Download + AES-256 decrypt
- SQLite integrity validation
- Database replacement with restart prompt

#### [NEW] `ShopERP.Application/Services/SessionService.cs`
- Singleton holding current authenticated `UserDto`
- Thread-safe property access

#### [NEW] `ShopERP.Application/DTOs/Auth/GoogleUserInfoDto.cs`
- Properties: `GoogleUserId`, `FullName`, `Email`, `ProfilePictureUrl`

#### [NEW] `ShopERP.Application/DTOs/Backup/BackupFileInfoDto.cs`
- Properties: `FileName`, `DriveFileId`, `BackupDate`, `Size`, `Status`

#### [NEW] `ShopERP.Application/DTOs/Backup/BackupSettingsDto.cs`
- Properties: `AutoBackupEnabled`, `Frequency`, `RetentionCount`, `LastBackupAt`, `NextScheduledBackup`

#### [MODIFY] [UserService.cs](file:///d:/myProject/Shop/ShopERP.Application/Services/UserService.cs)
- Replace SHA-256 `HashPassword`/`VerifyPassword` with BCrypt
- Add backward-compatible SHA-256 fallback + re-hash
- Add `UpdateLastLoginAsync` call on successful auth
- Add `AuthenticateWithGoogleAsync(GoogleUserInfoDto)` method
- Add `CreateFromGoogleAsync(GoogleUserInfoDto)` method

#### [MODIFY] [ShopERP.Application.csproj](file:///d:/myProject/Shop/ShopERP.Application/ShopERP.Application.csproj)
Add packages:
- `Google.Apis.Auth` (1.68.*)
- `Google.Apis.Drive.v3` (1.68.*)
- `Google.Apis.Oauth2.v2` (1.68.*)
- `BCrypt.Net-Next` (4.0.3)

#### [MODIFY] [ServiceCollectionExtensions.cs](file:///d:/myProject/Shop/ShopERP.Application/Bootstrap/ServiceCollectionExtensions.cs)
- Register: `ISessionService → SessionService` (Singleton)
- Register: `IGoogleAuthService → GoogleAuthService` (Transient)
- Register: `IGoogleDriveBackupService → GoogleDriveBackupService` (Transient)
- Register: `IBackupService → BackupService` (Transient)
- Register: `IRestoreService → RestoreService` (Transient)

---

### Phase 4: ViewModels

#### [NEW] [LoginViewModel.cs](file:///d:/myProject/Shop/ShopERP.ViewModels/LoginViewModel.cs)
- Properties: `Username`, `Password`, `IsPasswordVisible`, `RememberMe`, `StatusMessage`, `StatusColor`, `IsLoading`
- Commands: `LoginCommand`, `GoogleSignInCommand`, `ForgotPasswordCommand`, `ExitCommand`, `TogglePasswordVisibilityCommand`
- Event: `LoginSuccessful` (to signal App.xaml.cs)
- Loads remembered username on init, saves on "Remember Me"

#### [NEW] [BackupSettingsViewModel.cs](file:///d:/myProject/Shop/ShopERP.ViewModels/BackupSettingsViewModel.cs)
- Properties: `IsGoogleConnected`, `GoogleAccountEmail`, `AutoBackupEnabled`, `SelectedFrequency`, `RetentionCount`, `LastBackupTime`, `BackupProgress`, `IsBackingUp`, `BackupHistory` (ObservableCollection)
- Commands: `ConnectGoogleCommand`, `DisconnectGoogleCommand`, `BackupNowCommand`, `RestoreBackupCommand`, `SaveSettingsCommand`

#### [MODIFY] [MainViewModel.cs](file:///d:/myProject/Shop/ShopERP.ViewModels/MainViewModel.cs)
- Inject `ISessionService` to display current user info
- Replace hardcoded `CurrentUser => "Admin User"` with `_session.CurrentUser?.FullName`

---

### Phase 5: Views (XAML)

#### [NEW] `ShopERP/Views/LoginWindow.xaml` + `.cs`
Modern professional login window:
- Glass-effect card on a gradient background
- Company logo area, Username/Password fields with Material Design styling
- Password show/hide toggle (eye icon)
- Remember Me checkbox
- Full-width Login button with loading spinner
- "Continue with Google" branded button
- Forgot Password link, Exit button
- Status message area with color coding
- Keyboard navigation (Enter → Login)

#### [NEW] `ShopERP/Views/Pages/BackupSettingsPage.xaml` + `.cs`
WhatsApp-style backup settings:
- Google Account connection card
- Backup Now button with progress ring
- Last backup info, auto-backup toggle
- Frequency selector, retention slider
- Backup history list, restore button

---

### Phase 6: App Startup & DI

#### [MODIFY] [App.xaml.cs](file:///d:/myProject/Shop/ShopERP/App.xaml.cs)
- Show `LoginWindow` on startup instead of `MainWindow`
- On `LoginSuccessful` event → close LoginWindow → show MainWindow
- Register new ViewModels in DI: `LoginViewModel`, `BackupSettingsViewModel`

#### [MODIFY] [App.xaml](file:///d:/myProject/Shop/ShopERP/App.xaml)
- Add DataTemplate: `BackupSettingsViewModel` → `BackupSettingsPage`

#### [MODIFY] [NavigationService.cs](file:///d:/myProject/Shop/ShopERP.ViewModels/Navigation/NavigationService.cs)
- Add route: `"BackupSettings"` → `BackupSettingsViewModel`

#### [MODIFY] [AppConstants.cs](file:///d:/myProject/Shop/ShopERP.Shared/Constants/AppConstants.cs)
- Add `Google` inner class with `ClientId`, `ClientSecret`, `RedirectUri`, `DriveBackupFolderName`
- Add `Backup` inner class with `TempBackupDir`, `DefaultRetentionCount`

#### [MODIFY] [ShopERP.Infrastructure.csproj](file:///d:/myProject/Shop/ShopERP.Infrastructure/ShopERP.Infrastructure.csproj)
- Add `BCrypt.Net-Next` (4.0.3)

---

## File Summary

| Category | New Files | Modified Files |
|:---------|:----------|:---------------|
| Infrastructure Repos | 3 | 0 |
| Infrastructure DI | 0 | 1 (ServiceCollectionExtensions) |
| Application Interfaces | 5 | 0 |
| Application Services | 5 | 1 (UserService) |
| Application DTOs | 3 | 0 |
| Application DI | 0 | 1 (ServiceCollectionExtensions) |
| Application csproj | 0 | 1 |
| ViewModels | 2 | 1 (MainViewModel) |
| Views (XAML) | 2 windows | 0 |
| App Startup | 0 | 2 (App.xaml, App.xaml.cs) |
| Navigation | 0 | 1 (NavigationService) |
| Constants | 0 | 1 (AppConstants) |
| Infrastructure csproj | 0 | 1 |
| **Total** | **20 new** | **10 modified** |

---

## Verification Plan

### Automated Tests
```powershell
# Build entire solution to verify no compilation errors
dotnet build d:\myProject\Shop\ShopERP.slnx
```

### Manual Verification
1. Launch app → verify LoginWindow appears first
2. Login with `admin` / `admin123` → verify MainWindow opens
3. Navigate to Settings → verify Backup section links to BackupSettingsPage
4. Verify "Continue with Google" shows meaningful error if credentials not configured
