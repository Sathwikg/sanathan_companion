using App.Core.Models;
namespace App.Core.Config;

/// <summary>
/// Every REST path the clients call, in one place.
/// </summary>
/// <remarks>
/// Paths are relative to <see cref="AppConfig.ApiBaseUrl"/> and therefore carry no leading slash —
/// <c>HttpClient</c> resolves a leading-slash path against the authority and would drop the
/// <c>/api</c> segment the base address ends with.
/// <para>
/// The point of this file is that adding, renaming or versioning an endpoint is a one-file edit
/// that the compiler then walks through every call site of. Query strings that vary per call are
/// built by the small helpers at the bottom rather than concatenated at the call site, so escaping
/// is applied in exactly one place too.
/// </para>
/// </remarks>
public static class ApiRoutes
{
    public static class Auth
    {
        public const string Register = "auth/register";
        public const string Login = "auth/login";
        public const string ChangePassword = "auth/change-password";
        /// <summary>Anonymous: possession of the refresh token IS the credential.</summary>
        public const string Refresh = "auth/refresh";
        /// <summary>Anonymous too, and always 204 — see AuthController.Logout.</summary>
        public const string Logout = "auth/logout";

        /// <summary>Anonymous: a Google ID token is the credential. Answers with an outcome, not always a session.</summary>
        public const string Google = "auth/google";
        /// <summary>Anonymous: completes registration with the ticket a Google sign-in handed back.</summary>
        public const string GoogleRegister = "auth/google/register";
        /// <summary>Anonymous: connects Google to an existing account, given its password.</summary>
        public const string GoogleLink = "auth/google/link";
    }

    public static class Dashboard
    {
        public const string Mine = "dashboard";
        public const string Admin = "dashboard/admin";
        public static string TodayBhakti(Guid? regionId) => Query("dashboard/today-bhakti", ("regionId", regionId));
        public static string TodayFestivals(Guid? regionId) => Query("dashboard/today-festivals", ("regionId", regionId));
        public static string Prayers(Guid? regionId) => Query("dashboard/prayers", ("regionId", regionId));
    }

    public static class MenuModules
    {
        public const string Root = "menumodules";
        public const string Tree = "menumodules/tree";
        /// <summary>The navigation menu, filtered server-side by the caller's role and this platform.</summary>
        public static string Menu(string platform) => Query("menumodules/menu", ("platform", platform));
        public static string ById(Guid id) => $"menumodules/{id}";
        public static string Status(Guid id) => $"menumodules/{id}/status";
    }

    public static class Roles
    {
        public const string Root = "roles";
        public static string Search(string? search) => Query("roles", ("search", search));
        public static string ById(int roleId) => $"roles/{roleId}";
    }

    public static class AccessRights
    {
        public const string Roles = "accessrights/roles";
        public static string ForRole(int roleId) => $"accessrights/{roleId}";
    }

    public static class Localization
    {
        public const string Locales = "localization/locales";
        public const string Matrix = "localization/matrix";
        public const string EntityMatrix = "localization/entity-matrix";
        public const string Dictionary = "localization/dictionary";
        public const string HarvestDictionary = "localization/dictionary/harvest";

        public static string Bundle(string code) => $"localization/bundle/{Escape(code)}";
        public static string Labels(Guid languageId) => $"localization/labels/{languageId}";
        public static string Forms(Guid languageId) => $"localization/forms/{languageId}";
        public static string Entities(Guid languageId) => $"localization/entities/{languageId}";
        public static string Export(Guid languageId) => $"localization/export/{languageId}";
        public static string MatrixScoped(string? scope) => Query("localization/matrix", ("scope", scope));

        public static string DictionaryPage(string? category, string? search, bool missingOnly, int page, int pageSize)
            => Query("localization/dictionary",
                ("page", page),
                ("pageSize", pageSize),
                ("missingOnly", missingOnly ? "true" : null),
                ("category", category),
                ("search", search));
    }

    public static class Regions
    {
        public const string Root = "regions";
        public const string Options = "regions/options";
        public static string ById(Guid id) => $"regions/{id}";
        public static string Status(Guid id) => $"regions/{id}/status";
    }

    public static class Festivals
    {
        public const string Root = "festivals";
        public const string Years = "festivals/years";
        public static string ForYear(int year) => Query("festivals", ("year", year));
        public static string ById(Guid id) => $"festivals/{id}";
        public static string Status(Guid id) => $"festivals/{id}/status";
    }

    public static class Deities
    {
        public const string Root = "deities";
        public const string FormOptions = "deities/form-options";
        public static string ById(Guid id) => $"deities/{id}";
        public static string Status(Guid id) => $"deities/{id}/status";
    }

    public static class Users
    {
        public const string Root = "users";
        public static string ById(Guid id) => $"users/{id}";
        /// <summary>One page of the user's sadhana history; a page is <paramref name="pageSize"/> practice days.</summary>
        public static string Sadhana(Guid id, int page, int pageSize) => $"users/{id}/sadhana?page={page}&pageSize={pageSize}";
        /// <summary>Opens or closes an account; closing also ends its live sessions.</summary>
        public static string Status(Guid id) => $"users/{id}/status";
    }

    public static class Profile
    {
        public const string Me = "profile/me";
        public const string Region = "profile/region";
        /// <summary>Everything the app holds about the caller, as a JSON download.</summary>
        public const string Export = "profile/export";
        /// <summary>DELETE — erases the caller's account and everything belonging to them.</summary>
        public const string DeleteMe = "profile/me";
        /// <summary>GET — the notice accepted, the optional consents and the nominee.</summary>
        public const string Privacy = "profile/privacy";
        public const string PrivacyNotice = "profile/privacy/notice";
        public const string UsageAnalytics = "profile/privacy/usage-analytics";
        public const string Nominee = "profile/privacy/nominee";
    }

    public static class Sadhana
    {
        public const string Log = "sadhana/log";
        public const string Streak = "sadhana/streak";
        public static string Today(Guid? regionId) => Query("sadhana/today", ("regionId", regionId));
        public static string Chants(string? search, Guid? regionId) => Query("sadhana/chants", ("search", search), ("regionId", regionId));
        public static string Chant(Guid id) => $"sadhana/chants/{id}";
        public static string ChantSettings(Guid id) => $"sadhana/chants/{id}/settings";
    }

    public static class Panchangam
    {
        public const string Root = "panchangam";
        public const string Options = "panchangam/options";
        public const string Generate = "panchangam/generate";

        public static string List(int? year, Guid? regionId, DateOnly? from, DateOnly? to, string? search)
            => Query("panchangam",
                ("year", year),
                ("regionId", regionId),
                ("from", from),
                ("to", to),
                ("search", search));

        public static string ByDate(DateOnly date, Guid regionId)
            => Query("panchangam/by-date", ("date", date), ("regionId", regionId));

        /// <summary>POST, not GET: the body keeps the seeker's coordinates out of every access log.</summary>
        public const string Compute = "panchangam/compute";
    }

    public static class Calendar
    {
        public static string Month(int year, int month, Guid? regionId)
            => Query("calendar/month", ("year", year), ("month", month), ("regionId", regionId));

        public const string Events = "calendar/events";
        public static string EventsBetween(DateOnly from, DateOnly to) => Query("calendar/events", ("from", from), ("to", to));
        public static string Event(Guid id) => $"calendar/events/{id}";
    }

    public static class Languages
    {
        public const string Root = "languages";
        public const string ByRegion = "languages/by-region";
        public static string List(Guid? regionId, string? search) => Query("languages", ("regionId", regionId), ("search", search));
        public static string ById(Guid id) => $"languages/{id}";
        public static string Status(Guid id) => $"languages/{id}/status";
    }

    public static class Chants
    {
        public const string Root = "chants";
        public static string ById(Guid id) => $"chants/{id}";
        public static string Status(Guid id) => $"chants/{id}/status";
    }

    public static class ChantConfigs
    {
        public const string Root = "chantconfigs";
        public const string FormOptions = "chantconfigs/form-options";
        public static string List(Guid? chantId, Guid? deityId, string? search) => Query("chantconfigs", ("chantId", chantId), ("deityId", deityId), ("search", search));
        public static string ById(Guid id) => $"chantconfigs/{id}";
        public static string Status(Guid id) => $"chantconfigs/{id}/status";
    }

    public static class Notifications
    {
        /// <summary>Admin: which modules may notify at all.</summary>
        public const string Config = "notificationconfig";
        /// <summary>The signed-in user's own preferences, and whether each would fire right now.</summary>
        public const string Mine = "notifications/me";
        /// <summary>This phone introducing itself for push.</summary>
        public const string Devices = "notifications/devices";
        /// <summary>This phone taking itself off the list at sign-out. Needs no session.</summary>
        public const string RemoveDevice = "notifications/devices/remove";
        public static string Inbox(int take) => $"notifications/inbox?take={take}";
        public const string InboxRead = "notifications/inbox/read";
    }

    /// <summary>The administrator's notification console.</summary>
    public static class NotificationConsole
    {
        public const string Overview = "notification-console/overview";
        public static string Logs(string? kind, string? status, string? search, int page, int pageSize)
            => Query("notification-console/logs", ("kind", kind), ("status", status), ("search", search), ("page", page), ("pageSize", pageSize));
        public static string Runs(string? kind, int take) => Query("notification-console/runs", ("kind", kind), ("take", take));
        public static string Devices(int take) => $"notification-console/devices?take={take}";
        public const string RunAll = "notification-console/run";
        public static string RunKind(string kind) => $"notification-console/kinds/{Uri.EscapeDataString(kind)}/run";
        public static string TestKind(string kind) => $"notification-console/kinds/{Uri.EscapeDataString(kind)}/test";
        public static string KindEnabled(string kind) => $"notification-console/kinds/{Uri.EscapeDataString(kind)}/enabled";
        public const string Broadcast = "notification-console/broadcast";
    }

    public static class Ads
    {
        /// <summary>Admin: the whole ad configuration screen.</summary>
        public const string Config = "adconfig";

        /// <summary>What one form should show on the calling platform.</summary>
        public static string Slot(Guid menuModuleId, string platform)
            => Query($"ads/slot/{menuModuleId}", ("platform", platform));
    }

    public static class IssueTypes
    {
        public const string Root = "issuetypes";
        public const string Active = "issuetypes/active";
        public static string ById(Guid id) => $"issuetypes/{id}";
        public static string Status(Guid id) => $"issuetypes/{id}/status";
    }

    public static class Favorites
    {
        public const string Root = "favorites";
        public const string Ids = "favorites/ids";
        public const string Toggle = "favorites/toggle";
    }

    public static class Feedback
    {
        public const string Root = "feedback";
        public const string Dashboard = "feedback/dashboard";
        public static string Status(Guid id) => $"feedback/{id}/status";
    }

    public static class Pujas
    {
        public const string Root = "pujas";
        public const string FormOptions = "pujas/form-options";
        public static string ById(Guid id) => $"pujas/{id}";
        public static string Status(Guid id) => $"pujas/{id}/status";
    }

    public static class PujaProcess
    {
        public const string Festivals = "pujaprocess/festivals";
        public static string Config(Guid pujaId) => $"pujaprocess/config/{pujaId}";
        public static string Pujas(Guid? festivalId) => Query("pujaprocess/pujas", ("festivalId", festivalId));
        public static string Puja(Guid pujaId) => $"pujaprocess/puja/{pujaId}";
    }

    public static class Wallpapers
    {
        public const string Root = "wallpapers";
        public static string Deities(bool onlyWithWallpapers) => Query("wallpapers/deities", ("onlyWithWallpapers", onlyWithWallpapers ? "true" : "false"));
        public static string ForDeity(Guid deityId, bool activeOnly) => Query($"wallpapers/deity/{deityId}", ("activeOnly", activeOnly ? "true" : "false"));
        public static string ById(Guid id) => $"wallpapers/{id}";
    }

    /// <summary>
    /// Endpoints that stream bytes rather than JSON, so a browser element fetches them directly
    /// instead of <see cref="System.Net.Http.HttpClient"/>.
    /// </summary>
    /// <remarks>
    /// These belong in an <c>src</c> or <c>href</c>, which means they need an ABSOLUTE url — the
    /// page's own origin is the app, not the API. Combine with
    /// <see cref="AppConfig.Absolute"/>: <c>Config.Absolute(ApiRoutes.Media.DeityImage(id))</c>.
    /// All four are <c>[AllowAnonymous]</c> server-side precisely so an &lt;img&gt; can reach them
    /// without a bearer token — which is why they instead require a ticket in the query string.
    /// Build them through <c>MediaUrlBuilder.Absolute</c>, which attaches it.
    /// </remarks>
    public static class Media
    {
        /// <summary>The short-lived ticket the four byte endpoints below require.</summary>
        public const string Ticket = "media/ticket";

        public static string DeityImage(Guid deityId) => $"deities/{deityId}/image";
        public static string ChantAudio(Guid chantConfigId) => $"chantconfigs/{chantConfigId}/audio";
        public static string WallpaperImage(Guid wallpaperId) => $"wallpapers/{wallpaperId}/image";
        /// <summary>Same bytes as <see cref="WallpaperImage"/>, but with a Content-Disposition that saves them.</summary>
        public static string WallpaperDownload(Guid wallpaperId) => $"wallpapers/{wallpaperId}/download";
    }

    public static class Audit
    {
        /// <summary>Admin: the switches and per-form rules.</summary>
        public const string Config = "audit/config";
        /// <summary>A page visit by the signed-in user.</summary>
        public const string Activity = "audit/activity";
        /// <summary>Anonymous: a client-side crash report.</summary>
        public const string Errors = "audit/errors";

        public static string Sessions(AuditLogQuery q) => Page("audit/sessions", q);
        public static string Activities(AuditLogQuery q) => Page("audit/activities", q);
        public static string DataLogs(AuditLogQuery q) => Page("audit/data-logs", q);
        public static string ErrorLogs(AuditLogQuery q) => Page("audit/errors", q);
        public static string ResolveError(Guid id) => $"audit/errors/{id}/resolve";

        private static string Page(string path, AuditLogQuery q) => Query(path,
            ("page", q.Page),
            ("pageSize", q.PageSize),
            ("search", q.Search),
            ("from", q.From),
            ("to", q.To),
            ("action", q.Action),
            ("source", q.Source),
            ("resolved", q.Resolved));
    }

    public static class Hangfire
    {
        public const string Root = "hangfire";
        public const string Stats = "hangfire/stats";
        public const string RecurringJobs = "hangfire/recurring-jobs";
        public const string FailedJobs = "hangfire/failed-jobs";
        public static string TriggerRecurringJob(string jobId) => $"hangfire/recurring-jobs/{jobId}/trigger";
        public static string RetryFailedJob(string jobId) => $"hangfire/failed-jobs/{jobId}/retry";
        public static string DeleteFailedJob(string jobId) => $"hangfire/failed-jobs/{jobId}";
        public const string TriggerCleanup = "hangfire/trigger-cleanup";
        public const string TriggerDataSync = "hangfire/trigger-data-sync";
    }

    public static class PushNotifications
    {
        public const string Root = "push-notifications";
        public const string Stats = "push-notifications/stats";
        public const string Config = "push-notifications/config";
        public const string CleanupTokens = "push-notifications/cleanup-tokens";
        public const string DeviceTokens = "push-notifications/device-tokens";
        public static string DeviceToken(string token) => $"push-notifications/device-tokens/{token}";
        public const string SendToUsers = "push-notifications/send-to-users";
        public const string SendToModule = "push-notifications/send-to-module";
        public const string SendTest = "push-notifications/send-test";
    }

    // ------------------------------------------------------------------ helpers

    /// <summary>
    /// Appends only the parameters that carry a value, so an all-null call returns the bare path
    /// and never a dangling "?". Values are formatted the way the API's model binder expects:
    /// invariant for doubles (a comma decimal separator would be read as two arguments) and
    /// yyyy-MM-dd for dates.
    /// </summary>
    private static string Query(string path, params (string Key, object? Value)[] parameters)
    {
        var parts = new List<string>(parameters.Length);

        foreach (var (key, value) in parameters)
        {
            var formatted = Format(value);
            if (formatted is null) continue;
            parts.Add($"{key}={Escape(formatted)}");
        }

        return parts.Count == 0 ? path : $"{path}?{string.Join("&", parts)}";
    }

    private static string? Format(object? value) => value switch
    {
        null => null,
        string s => string.IsNullOrWhiteSpace(s) ? null : s.Trim(),
        DateOnly d => d.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
        // Kept although no route passes a double today: the next one that does must not be
        // formatted under a comma-decimal culture, where 17,385 would bind as two values.
        double d => d.ToString(System.Globalization.CultureInfo.InvariantCulture),
        bool b => b ? "true" : "false",
        IFormattable f => f.ToString(null, System.Globalization.CultureInfo.InvariantCulture),
        _ => value.ToString()
    };

    private static string Escape(string value) => Uri.EscapeDataString(value);
}
