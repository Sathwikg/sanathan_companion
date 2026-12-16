using App.Core.Models;

namespace App.Core.Services;

public interface IApiClient
{
    Task<(bool Success, string Message)> RegisterAsync(RegisterRequest request);
    Task<(bool Success, AuthResponse? Data, string Error)> LoginAsync(LoginRequest request);

    /// <summary>Presents a Google ID token. Success means an outcome came back; the outcome may still ask for more.</summary>
    Task<(bool Success, GoogleSignInResult? Data, string Error)> SignInWithGoogleAsync(string idToken);

    /// <summary>Completes registration after a first Google sign-in and returns a session.</summary>
    Task<(bool Success, AuthResponse? Data, string Error)> RegisterWithGoogleAsync(GoogleRegisterRequest request);

    /// <summary>Connects Google to an existing account with its password and returns a session.</summary>
    Task<(bool Success, AuthResponse? Data, string Error)> LinkGoogleAsync(GoogleLinkRequest request, string email);
    Task<DashboardModel?> GetDashboardAsync();
    Task<(bool Ok, AdminDashboardModel? Data, bool Forbidden, string Error)> GetAdminDashboardAsync();
    Task<TodayBhakti?> GetTodayBhaktiAsync(Guid? regionId = null);
    Task<PrayersResult?> GetPrayersAsync(Guid? regionId = null);
    /// <summary>Today's festivals in the region with the deities each honours; empty on an ordinary day.</summary>
    Task<List<CalendarFestival>> GetTodayFestivalsAsync(Guid? regionId = null);

    // Menu modules
    Task<List<MenuTreeNode>> GetMenuAsync();
    Task<List<MenuTreeNode>> GetModuleTreeAsync();
    Task<List<MenuModuleModel>> GetModulesAsync();
    Task<MenuModuleModel?> GetModuleAsync(Guid id);
    Task<(bool Success, string Error)> CreateModuleAsync(MenuModuleRequest request);
    Task<(bool Success, string Error)> UpdateModuleAsync(Guid id, MenuModuleRequest request);
    Task<(bool Success, string Error)> SetModuleStatusAsync(Guid id, bool isActive);

    // Roles (Role master)
    Task<(bool Ok, List<RoleModel> Roles, bool Forbidden, string Error)> GetRolesAsync(string? search = null);
    Task<RoleModel?> GetRoleAsync(int roleId);
    Task<(bool Success, string Error)> CreateRoleAsync(RoleRequest request);
    Task<(bool Success, string Error)> UpdateRoleAsync(int roleId, RoleRequest request);
    Task<(bool Success, string Error)> DeleteRoleAsync(int roleId);

    // Localization
    Task<List<LocaleModel>> GetLocalesAsync();
    Task<LocalizationBundle?> GetLocalizationBundleAsync(string code);
    Task<LabelEditorModel?> GetLabelEditorAsync(Guid languageId);
    Task<(bool Success, string Error)> SaveLabelsAsync(Guid languageId, SaveLabelsRequest request);
    Task<LanguageFormMatrixModel?> GetLanguageFormsAsync(Guid languageId);
    Task<(bool Success, string Error)> SaveLanguageFormsAsync(Guid languageId, SaveLanguageFormsRequest request);
    Task<List<EntityTranslationRow>> GetEntityTranslationsAsync(Guid languageId);
    Task<(bool Success, string Error)> SaveEntityTranslationsAsync(Guid languageId, SaveEntityTranslationsRequest request);
    Task<Dictionary<string, string>> ExportLocalizationAsync(Guid languageId);
    Task<TranslationMatrix?> GetTranslationMatrixAsync(string? scope);
    Task<(bool Success, string Error)> SaveTranslationMatrixAsync(SaveMatrixRequest request);
    Task<EntityMatrix?> GetEntityMatrixAsync();
    Task<(bool Success, string Error)> SaveEntityMatrixAsync(SaveEntityMatrixRequest request);
    Task<DictionaryPage?> GetDictionaryAsync(string? category, string? search, bool missingOnly, int page, int pageSize);
    Task<(bool Success, string Error)> SaveDictionaryAsync(SaveDictionaryRequest request);
    Task<HarvestResult?> HarvestDictionaryAsync();

    // Access rights (role × form × web/mobile)
    Task<List<AccessRoleModel>> GetAccessRolesAsync();
    Task<AccessMatrixModel?> GetAccessMatrixAsync(int roleId);
    Task<(bool Success, string Error)> SaveAccessRightsAsync(int roleId, SaveAccessRightsRequest request);

    // Regions
    Task<List<RegionModel>> GetRegionsAsync();

    /// <summary>Active regions (id + name). Works anonymously — used by the registration form.</summary>
    Task<List<RegionOption>> GetRegionOptionsAsync();
    Task<RegionModel?> GetRegionAsync(Guid id);
    Task<(bool Success, string Error)> CreateRegionAsync(RegionRequest request);
    Task<(bool Success, string Error)> UpdateRegionAsync(Guid id, RegionRequest request);
    Task<(bool Success, string Error)> SetRegionStatusAsync(Guid id, bool isActive);

    // Festivals
    Task<List<int>> GetFestivalYearsAsync();
    Task<List<FestivalModel>> GetFestivalsAsync(int year);
    Task<FestivalModel?> GetFestivalAsync(Guid id);
    Task<(bool Success, string Error)> CreateFestivalAsync(FestivalRequest request);
    Task<(bool Success, string Error)> UpdateFestivalAsync(Guid id, FestivalRequest request);
    Task<(bool Success, string Error)> SetFestivalStatusAsync(Guid id, bool isActive);

    // Deities
    Task<List<DeityModel>> GetDeitiesAsync();
    Task<DeityModel?> GetDeityAsync(Guid id);
    Task<DeityFormOptions> GetDeityFormOptionsAsync();
    Task<(bool Success, string Error)> CreateDeityAsync(DeityRequest request);
    Task<(bool Success, string Error)> UpdateDeityAsync(Guid id, DeityRequest request);
    Task<(bool Success, string Error)> SetDeityStatusAsync(Guid id, bool isActive);

    // Users (admin)
    Task<(bool Ok, List<UserListItem> Users, bool Forbidden, string Error)> GetUsersAsync();
    Task<UserProfile?> GetUserProfileAsync(Guid id);
    Task<UserSadhanaPage?> GetUserSadhanaAsync(Guid id, int page, int pageSize);

    // Signed-in user's own profile
    Task<MyProfile?> GetMyProfileAsync();
    Task<(bool Success, string Error)> SetDefaultRegionAsync(Guid? regionId);

    /// <summary>Changes the caller's own password. Returns the server's message on failure.</summary>
    /// <summary>Changes the password and returns a fresh token pair; null when the current one is wrong.</summary>
    Task<(bool Success, AuthResponse? Data, string Error)> ChangePasswordAsync(ChangePasswordRequest request);

    /// <summary>Best-effort revocation of the refresh-token family. Never throws, never reports.</summary>
    Task LogoutAsync(string refreshToken);

    /// <summary>The ticket an &lt;img&gt; or &lt;audio&gt; URL has to carry. See MediaUrlBuilder.</summary>
    Task<MediaTicket?> GetMediaTicketAsync();

    /// <summary>The bytes behind a ticketed media URL, or null when the server refuses it.</summary>
    Task<MediaFile?> GetMediaFileAsync(string url);

    /// <summary>Opens or closes another account. Administrators only.</summary>
    Task<(bool Success, string Error)> SetUserStatusAsync(Guid userId, bool isActive);

    /// <summary>Everything the app holds about the caller, as pretty-printed JSON.</summary>
    Task<(bool Success, string Json, string Error)> ExportMyDataAsync();

    /// <summary>Permanently deletes the caller's account. Requires their password.</summary>
    Task<(bool Success, string Error)> DeleteMyAccountAsync(DeleteAccountRequest request);

    // Privacy (Digital Personal Data Protection Act, 2023)
    Task<PrivacySettings?> GetPrivacyAsync();
    Task<(PrivacySettings? Data, string Error)> AcceptPrivacyNoticeAsync(AcceptNoticeRequest request);
    Task<(PrivacySettings? Data, string Error)> SetUsageAnalyticsAsync(bool enabled);
    Task<(PrivacySettings? Data, string Error)> SetNomineeAsync(NomineeRequest request);

    // Sadhana
    Task<SadhanaToday?> GetSadhanaTodayAsync(Guid? regionId = null);
    Task<List<SadhanaChant>> GetSadhanaChantsAsync(string? search = null, Guid? regionId = null);
    Task<SadhanaChantDetail?> GetSadhanaChantAsync(Guid id);
    Task<LogCountResult?> LogSadhanaCountAsync(LogCountRequest request);
    Task<SadhanaStreak?> GetSadhanaStreakAsync();

    /// <summary>Saves the seeker's own mala size and vibration choice; returns the chant as it now stands.</summary>
    Task<(bool Success, SadhanaChantDetail? Chant, string Error)> SaveSadhanaChantSettingsAsync(Guid id, SaveChantSettingsRequest request);

    // Panchangam
    Task<PanchangamOptions> GetPanchangamOptionsAsync();
    Task<List<PanchangamModel>> GetPanchangamsAsync(int? year = null, Guid? regionId = null, DateOnly? from = null, DateOnly? to = null, string? search = null);
    Task<PanchangamModel?> GetPanchangamByDateAsync(DateOnly date, Guid regionId);
    Task<PanchangamModel?> ComputePanchangamAsync(double lat, double lon, DateOnly? date = null, string? place = null);
    Task<(bool Success, GenerateResult? Result, string Error)> GeneratePanchangamAsync(GeneratePanchangamRequest request);

    // Calendar
    Task<CalendarMonth?> GetCalendarMonthAsync(int year, int month, Guid? regionId);
    Task<List<CalendarEventModel>> GetCalendarEventsAsync(DateOnly from, DateOnly to);
    Task<(bool Success, CalendarEventModel? Event, string Error)> CreateCalendarEventAsync(SaveCalendarEventRequest request);
    Task<(bool Success, CalendarEventModel? Event, string Error)> UpdateCalendarEventAsync(Guid id, SaveCalendarEventRequest request);
    Task<(bool Success, string Error)> DeleteCalendarEventAsync(Guid id);

    // Ads
    /// <summary>Admin: the whole ad configuration screen in one call.</summary>
    Task<AdConfigModel?> GetAdConfigAsync();
    Task<(bool Success, string Error)> SaveAdConfigAsync(SaveAdConfigRequest request);

    /// <summary>What every place in the app should show this seeker on the calling platform.</summary>
    Task<List<AdSlotModel>> GetAdSlotsAsync(string platform);

    // Languages
    Task<List<LanguageModel>> GetLanguagesAsync(Guid? regionId = null, string? search = null);
    Task<LanguageModel?> GetLanguageAsync(Guid id);
    Task<List<RegionLanguagesModel>> GetLanguagesByRegionAsync();
    Task<(bool Success, string Error)> CreateLanguageAsync(LanguageRequest request);
    Task<(bool Success, string Error)> UpdateLanguageAsync(Guid id, LanguageRequest request);
    Task<(bool Success, string Error)> SetLanguageStatusAsync(Guid id, bool isActive);

    // Chant configs
    Task<List<ChantConfigListItem>> GetChantConfigsAsync(Guid? chantId = null, Guid? deityId = null, string? search = null);
    Task<ChantConfigModel?> GetChantConfigAsync(Guid id);
    Task<ChantConfigFormOptions> GetChantConfigFormOptionsAsync();
    Task<(bool Success, string Error)> CreateChantConfigAsync(ChantConfigRequest request);
    Task<(bool Success, string Error)> UpdateChantConfigAsync(Guid id, ChantConfigRequest request);
    Task<(bool Success, string Error)> SetChantConfigStatusAsync(Guid id, bool isActive);
    Task<(bool Success, string Error)> DeleteChantConfigAsync(Guid id);

    // Notifications
    Task<(bool Ok, NotificationConfigList? Data, bool Forbidden, string Error)> GetNotificationConfigAsync();
    Task<(bool Success, string Error)> SaveNotificationConfigAsync(SaveNotificationConfigRequest request);
    Task<MyNotificationSettings?> GetMyNotificationsAsync();
    Task<(bool Success, string Error)> SaveMyNotificationsAsync(SaveMyNotificationSettingsRequest request);

    /// <summary>Registers (or refreshes) this phone for push. False when the server refused it.</summary>
    Task<bool> RegisterPushDeviceAsync(RegisterDeviceRequest request);
    /// <summary>Takes this phone off the push list. Works without a session, so it also works at an expired sign-out.</summary>
    Task RemovePushDeviceAsync(string token);
    /// <summary>The notifications this seeker was sent, newest first, with the unread count.</summary>
    Task<Inbox?> GetNotificationInboxAsync(int take = 30);
    Task MarkNotificationInboxReadAsync();

    // Notification console (admin)
    Task<ConsoleOverview?> GetNotificationConsoleOverviewAsync();
    Task<ConsoleLogPage?> GetNotificationConsoleLogsAsync(string? kind, string? status, string? search, int page, int pageSize = 50);
    Task<List<ConsoleRun>> GetNotificationConsoleRunsAsync(string? kind = null, int take = 50);
    Task<List<ConsoleDevice>> GetNotificationConsoleDevicesAsync(int take = 200);
    /// <summary>Runs one type now (or one ordinary pass over all, when null). Sends real notifications.</summary>
    Task<ConsoleActionResult> RunNotificationKindAsync(string? kind);
    /// <summary>Sends a sample of one type to the signed-in administrator's own phone.</summary>
    Task<ConsoleActionResult> TestNotificationKindAsync(string kind);
    Task<(bool Success, string Error)> SetNotificationKindEnabledAsync(string kind, bool enabled);
    Task<ConsoleActionResult> BroadcastNotificationAsync(ConsoleBroadcastRequest request);

    // Issue types (feedback master)
    Task<(bool Ok, List<IssueTypeModel> Items, bool Forbidden, string Error)> GetIssueTypesAsync();
    Task<List<IssueTypeModel>> GetActiveIssueTypesAsync();
    Task<(bool Success, string Error)> CreateIssueTypeAsync(IssueTypeRequest request);
    Task<(bool Success, string Error)> UpdateIssueTypeAsync(Guid id, IssueTypeRequest request);
    Task<(bool Success, string Error)> SetIssueTypeStatusAsync(Guid id, bool isActive);

    // Favorites
    Task<Favorites> GetFavoritesAsync();
    Task<FavoriteIds> GetFavoriteIdsAsync();
    Task<(bool Ok, bool IsFavorite, string Error)> ToggleFavoriteAsync(string type, Guid itemId);

    // Feedback
    Task<(bool Success, string Error)> SubmitFeedbackAsync(SubmitFeedbackRequest request);
    Task<(bool Ok, List<FeedbackItem> Items, bool Forbidden, string Error)> GetFeedbacksAsync();
    Task<(bool Ok, FeedbackDashboardModel? Data, bool Forbidden, string Error)> GetFeedbackDashboardAsync();
    Task<(bool Success, string Error)> SetFeedbackStatusAsync(Guid id, string status);

    // Puja process (admin config + user runtime)
    Task<PujaProcessConfigModel?> GetPujaProcessConfigAsync(Guid pujaId);
    Task<(bool Success, string Error)> SavePujaProcessConfigAsync(Guid pujaId, SavePujaProcessRequest request);
    Task<List<ProcessFestivalModel>> GetProcessFestivalsAsync();
    Task<List<ProcessPujaSummaryModel>> GetProcessPujasAsync(Guid? festivalId = null);
    Task<PujaProcessViewModel?> GetPujaProcessAsync(Guid pujaId);

    // Pujas
    Task<List<PujaModel>> GetPujasAsync();
    Task<PujaModel?> GetPujaAsync(Guid id);
    Task<PujaFormOptions> GetPujaFormOptionsAsync();
    Task<(bool Success, string Error)> CreatePujaAsync(PujaRequest request);
    Task<(bool Success, string Error)> UpdatePujaAsync(Guid id, PujaRequest request);
    Task<(bool Success, string Error)> SetPujaStatusAsync(Guid id, bool isActive);

    // Wallpapers
    Task<List<WallpaperDeityModel>> GetWallpaperDeitiesAsync(bool onlyWithWallpapers = false);
    Task<List<WallpaperModel>> GetWallpapersByDeityAsync(Guid deityId, bool activeOnly = true);
    Task<(bool Success, WallpaperUploadResult? Result, string Error)> UploadWallpapersAsync(CreateWallpapersRequest request);
    Task<(bool Success, string Error)> UpdateWallpaperAsync(Guid id, UpdateWallpaperRequest request);
    Task<(bool Success, string Error)> DeleteWallpaperAsync(Guid id);

    // Chants
    Task<List<ChantModel>> GetChantsAsync();
    Task<ChantModel?> GetChantAsync(Guid id);
    Task<(bool Success, string Error)> CreateChantAsync(ChantRequest request);
    Task<(bool Success, string Error)> UpdateChantAsync(Guid id, ChantRequest request);
    Task<(bool Success, string Error)> SetChantStatusAsync(Guid id, bool isActive);

    // Audit & Error Logging
    Task<AuditConfigResponseModel?> GetAuditConfigAsync();
    Task<(bool Success, string Error, AuditConfigResponseModel? Saved)> SaveAuditConfigAsync(SaveAuditConfigModel request);
    /// <summary>Fire and forget: never throws.</summary>
    Task LogActivityAsync(LogActivityRequestModel request);
    /// <summary>Fire and forget: never throws.</summary>
    Task LogErrorAsync(LogErrorRequestModel request);
    Task<AuditPageModel<AuditSessionLogModel>> GetAuditSessionsAsync(AuditLogQuery query);
    Task<AuditPageModel<AuditActivityLogModel>> GetAuditActivitiesAsync(AuditLogQuery query);
    Task<AuditPageModel<AuditDataLogModel>> GetAuditDataLogsAsync(AuditLogQuery query);
    Task<AuditPageModel<ErrorLogModel>> GetAuditErrorsAsync(AuditLogQuery query);
    Task<(bool Success, string Error, ErrorLogModel? Resolved)> ResolveAuditErrorAsync(Guid id);

    // Background jobs (admin)
    Task<HangfireStatsDto?> GetHangfireStatsAsync();
    Task<List<RecurringJobDto>> GetHangfireRecurringJobsAsync();
    Task<List<FailedJobDto>> GetHangfireFailedJobsAsync();
    Task<(bool Success, string Error)> TriggerHangfireRecurringJobAsync(string jobId);
    Task<(bool Success, string Error)> TriggerHangfireCleanupAsync();
    Task<(bool Success, string Error)> TriggerHangfireDataSyncAsync();
    Task<(bool Success, string Error)> RetryHangfireFailedJobAsync(string jobId);
    Task<(bool Success, string Error)> DeleteHangfireFailedJobAsync(string jobId);

    // Push notifications (admin)
    Task<PushNotificationStatsDto?> GetPushNotificationStatsAsync();
    /// <summary>The server's effective push settings, read-only and without secrets.</summary>
    Task<PushNotificationConfigDto?> GetPushNotificationConfigAsync();
    /// <summary>Removes device tokens unused for <paramref name="olderThanDays"/>; Deleted is how many went.</summary>
    Task<(bool Success, int Deleted, string Error)> CleanupPushNotificationTokensAsync(int olderThanDays = 30);
    Task<PushNotificationResult?> SendPushToUsersAsync(SendPushNotificationRequest request);
    Task<PushNotificationResult?> SendPushToModuleAsync(SendModuleNotificationRequest request);
    Task<PushNotificationResult?> SendTestPushNotificationAsync(SendTestNotificationRequest request);
}
