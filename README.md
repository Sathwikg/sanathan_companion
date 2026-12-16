# Nitya Sannidhi

A Hindu Dharma "spiritual companion" app. Two **standalone** applications that talk only over a REST API:

```
Application/
├── BackEnd/    Sanathana.Companion.sln            .NET 10 Clean Architecture Web API (repository + EF Core + PostgreSQL, JWT)
└── FrontEnd/   Sanathana.Companion.Frontend.sln   .NET 10 Blazor: shared UI rendered by a WASM web host and a MAUI mobile host
```

## Tech stack
- **API:** .NET 10, Clean Architecture (Domain / Application / Infrastructure / Api / Modules), repository + unit-of-work, EF Core + Npgsql, JWT bearer auth, FluentValidation, Serilog, Swagger.
- **Frontend:** .NET 10 Blazor. `App.Core` (models/services/auth), `App.UI.Shared` (shared Razor components + Hindu Dharma theme), `App.Web` (Blazor WebAssembly), `App.Mobile` (.NET MAUI Blazor Hybrid — **Android, iOS, Mac Catalyst** + Windows), `App.Tests`.
- **Database:** PostgreSQL on `localhost:5432`, database `sanathana_companion` (created + seeded automatically on first API run).

## Prerequisites
- .NET 10 SDK, `dotnet-ef` 10.x (`dotnet tool update --global dotnet-ef --version 10.*`).
- A running **PostgreSQL** on `localhost:5432`. Adjust credentials in `BackEnd/src/Sanathana.Companion.Api/appsettings.json` (`ConnectionStrings:DefaultConnection`).
- For the mobile app: `dotnet workload install maui-android maui-ios maui-maccatalyst maui-windows`.
- **Android additionally needs JDK 21** — the .NET 10 Android SDK rejects anything else (`error XA0030`). Android Studio ships one at `%LOCALAPPDATA%\Android\jdk`; point the build at it rather than changing `JAVA_HOME`:

  ```bash
  dotnet build FrontEnd/App.Mobile -f net10.0-android -p:JavaSdkDirectory="$LOCALAPPDATA/Android/jdk"
  ```
- iOS/Mac Catalyst **compile** on Windows, but producing a runnable app, an `.ipa` or a store upload needs a Mac (Pair to Mac, or a macOS build agent).

## Run
1. **Backend:** `RunBackend.cmd` → API on `http://localhost:7050`, Swagger at `/swagger`. Migrations + seed apply automatically on startup.
2. **Web:** `RunFrontend.cmd` → `http://localhost:7001` (calls the API at `:7050`).
3. **Mobile (Android emulator):** `dotnet build FrontEnd/App.Mobile -t:Run -f net10.0-android` (API reached via `http://10.0.2.2:7050`).
   **Mobile (iOS simulator, on a Mac):** `dotnet build FrontEnd/App.Mobile -t:Run -f net10.0-ios`
   **Mobile (Windows):** `dotnet build FrontEnd/App.Mobile -t:Run -f net10.0-windows10.0.19041.0`

## The mobile app

`App.Mobile` is a MAUI Blazor Hybrid host: iOS and Android run the *same* Razor pages as the web,
so every feature exists on both without being written twice. What differs is the shell.

| | Web | Mobile |
|---|---|---|
| Layout | `MainLayout` — top bar + left drawer | `MobileLayout` — top bar + **bottom navigation** |
| Chosen by | `Routes.razor`, from `AppConfig.Platform` | same |
| Skin | `theme.css` + `app.css` | the same, plus `mobile.css` (frosted chrome, gradients, safe-area insets) |
| Navigation | full menu tree in the rail | first four leaves of the menu as tabs; the rest behind **More** |
| Notifications | a page | a **bell in the top bar** with a live "active right now" panel |
| Profile | `/profile` | `/profile`, plus an account sheet on the avatar (streak, region, language, theme) |

The bottom bar is **not hardcoded**. It is built from `GET /api/menumodules/menu?platform=Mobile`,
so publishing a form to mobile (Modules → *Show in mobile*) or reordering it changes the tabs with
no app release. A form appears on a phone only when its **`ShowInMobile`** flag is set — including
for Admin — and, for every other role, only when Access Rights also grants it the *Mobile* column.

### The phone has its own home screen

The two hosts share every page except the one a seeker sees first. `Dashboard` (`/`) is laid out
for a desktop column — a 200px saffron hero, then a sadhana summary that wraps into three stacked
rows on a 375px screen — so the phone gets **`MobileDashboard`** (`/mobile-dashboard`) instead: a
one-line greeting, the same sadhana figures in a single four-cell row, then quick actions.

It is a **separate module**, not a variant of the dashboard, so an administrator can grant, reorder
or retire it on its own. Three things make that work, and all three are load-bearing:

| | |
|---|---|
| `ShowInMobile` | `mobileDashboard` is on, `dashboard` is **off** — otherwise the bar would carry two home tabs. |
| Landing route | `Dashboard` redirects to `/mobile-dashboard` when `AppConfig.IsMobile`. Login and Access-Denied both navigate to `""`, and the MAUI host cold-starts there, so the redirect — not the menu — is what moves those entry points. |
| `DisplayOrder` | Must stay ≤ 4. `MobileMenu.IsHome` only pins a `"/"` route, so ordering is the only thing keeping the home screen out of the **More** sheet. |

The endpoints it reads (`DashboardController`, plus the streak, chants and panchangam actions)
name **both** `dashboard` and `mobileDashboard`. `ModuleAccessFilter` resolves the module from the
endpoint's own attribute and never learns which page called it, so a seeker granted only the mobile
home would otherwise get a 403 on every widget. `SeedDataTests` pins the code, the flags and the
ordering, because `AccessRightsCatalog` compares codes **ordinally** — a row seeded as
`"MobileDashboard"` would look correct everywhere and refuse the form at run time.

### Configuration, in one place each

| Host | File | Notes |
|---|---|---|
| Mobile | `FrontEnd/App.Mobile/Resources/Raw/appsettings.json` | API URL per build configuration, timeout. Read once at start-up by `MobileSettings.Load()`. Packaged, so changing it means a rebuild. |
| Web | `FrontEnd/App.Web/wwwroot/appsettings.json` | API URL and `Platform`. Docker rewrites `ApiBaseUrl` at container start. |
| Both | `FrontEnd/App.Core/Config/ApiRoutes.cs` | **Every REST path the clients call.** No URL string is spelled out anywhere else. |
| Both | `FrontEnd/Branding/Branding.props` | **The app's name and logo.** That folder also holds the logo and icon files. See below. |

#### Rebranding

The app's name and logo are set in one place: `FrontEnd/Branding/`. Edit `Branding.props`
(name, logo glyph, optional logo image, icon and splash colours), replace the image files in
that folder if the artwork changes (keep the file names), and rebuild. The build carries those
values to:

- the web tab title, loading screen, favicon and static privacy page (`*.template.html`, stamped
  by `FrontEnd/Directory.Build.targets`)
- the phone's launcher and store name, window title, app icon, splash and loading screen
- every logo and name in the UI (`<AppLogo />` and `Brand.AppName`) and the Panchangam share card

The name is not translated. `BrandTests` fails the build if any frontend file spells it out
again. Two things stay as they are on purpose: the store identifier `com.sanathana.companion`,
because changing it after a release orphans installed copies, and the .NET namespaces.

Set `"Platform": "Mobile"` in the *web* `appsettings.json` to render the phone shell in a desktop
browser's device emulation — the quickest way to review mobile UI without a device.

## The calendar

`/calendar` (module code `calendar`, under **Sadhana**, published to mobile) draws one month of the
Hindu calendar for the region in the top bar. It is the first screen that joins four masters:

| Master | What the month takes from it |
|---|---|
| `Panchangams` | The tithi and nakshatra at sunrise, sunrise/sunset and the kalams. Stored rows first; any missing day is computed on the fly from the region's coordinates through the same `PanchangamComputeCache` the compute endpoint uses, so the two never disagree. |
| `Festivals` | The festivals dated in the month whose `Regions` CSV names the region (empty = everywhere). |
| `Deities` | Which deity a festival honours (`Deity.Festivals`, matched by name) and which deities a weekday belongs to (`Deity.Days`), filtered by `Deity.Regions`. |
| `CalendarEvents` | The signed-in seeker's own marks — a vratam, a puja, a birthday, a shraddha — one-off or repeating yearly by date. Removed with the account; included in the data export. |

Everything derived from the Panchangam text lives in `Application/HinduCalendar/CalendarRules.cs`, a
pure, tested module: the moon phase and lit fraction from the tithi index, the monthly observances a
tithi carries (Purnima, Amavasya, Ekadashi, Pradosham, Vinayaka/Sankashti Chaturthi, Masa Shivaratri,
Skanda Shashti, Durga Ashtami) and the **day reading**. The reading is good / neutral / caution from
a small score: the tithi class (rikta tithis Chaviti, Navami and Chaturdasi are avoided for beginnings;
Pournami is most favoured; Amavasya is for ancestors), the nakshatra's traditional gentleness or
harshness, the weekday (Tuesday and Saturday down, Thursday and Friday up) and whether a festival falls
that day. It is explained in words when a day is opened and the legend says plainly that it is not a
muhurtha. The server sends reason *codes*; the client puts them into the seeker's language.

Desktop shows the opened day in a side panel; a phone (and the MAUI shell always) opens the same
fragment as a bottom sheet — `viewport.js` answers the CSS breakpoint so the Razor side knows which
one is on screen. A guest browses everything shared; only the marks ask them to sign in.

### The Panchangam heals itself

`Panchangams` is derived data, never master data: every row is recomputable from a date and a region's
coordinates. `PanchangamCoverageJob` (Hangfire, `panchangam-coverage`) generates every missing day of
the current IST year and the next for every active region with coordinates — 45 seconds after start-up
and daily at 03:00 IST. Days already stored are skipped, so a steady-state run is a few queries; a
rebuilt database pays for the astronomy once (about 26k days for 36 regions and two years). The
administrator's **Generate** button on the Panchangam page still works for other years.

## Run with Docker (single server, API under `/api`)

`docker-compose.yml` brings up the whole stack. nginx is the only thing exposed; it
serves the Blazor WASM files and reverse-proxies `/api` to the API container, so
the app and the API share one origin (no CORS involved).

```
browser ──► web (nginx) :8080 ──┬─ /      static Blazor WebAssembly
                                └─ /api/  ──► api (.NET 10) ──► Supabase PostgreSQL
```

```bash
cp .env.example .env      # then edit it — CONNECTION_STRING and JWT_SECRET are required
docker compose up -d --build
```

Then open **http://localhost:8080**. The API is at **http://localhost:8080/api**.

### Supabase: use the session pooler, not the direct host

The direct host `db.<project-ref>.supabase.co` resolves to an **IPv6 address only**.
Docker's default bridge network is IPv4-only, so a container using it fails with
`Network is unreachable`. Take the **Session pooler** string instead —
*Dashboard → Project Settings → Database → Connection string → Session pooler* — which
is IPv4-reachable:

| | Direct (won't work in Docker) | Session pooler (use this) |
|---|---|---|
| Host | `db.<ref>.supabase.co` | `aws-<n>-<region>.pooler.supabase.com` |
| Port | 5432 | 5432 |
| Username | `postgres` | `postgres.<ref>` |

Stay on the **session** pooler (5432), not the transaction pooler (6543): EF Core runs
migrations on startup and Npgsql's prepared statements don't survive transaction mode.

The alternative fixes are Supabase's paid IPv4 add-on, or enabling IPv6 on the Docker
network — which also requires working IPv6 egress on the host.

No extra NuGet package is needed for this; `Microsoft.Extensions.Configuration.Json` is
already part of the ASP.NET Core host, and the connection string is supplied as the
`ConnectionStrings__DefaultConnection` environment variable rather than a config file.

### Notes

- `JWT_SECRET` must be random and at least 32 bytes; the API refuses to start on a
  placeholder containing `change-me`. Generate one with `openssl rand -base64 48`
  (or `[Convert]::ToBase64String((1..48 | % { Get-Random -Max 256 }))` in PowerShell).
- Migrations and seeding run on API startup against the Supabase database, so the first
  boot takes longer than later ones.
- **`SSL Mode=Require` is not the safe option.** In Npgsql it means "refuse to connect
  without TLS" and nothing more: no certificate chain check and no hostname check, so it
  stops eavesdropping on the hop to Supabase but not impersonation. Only `VerifyCA` and
  `VerifyFull` validate. (`Trust Server Certificate` is inert in Npgsql 10 — the property
  is obsolete and documented as doing nothing, so removing it changes no behaviour.)
  Download the CA from your Supabase project settings, put it where `SUPABASE_CA_PATH`
  points, and use `SSL Mode=VerifyFull;Root Certificate=/etc/ssl/supabase/prod-ca.crt`.
  Compose mounts it read-only; on Render add it as a Secret File. For a first-boot smoke
  test, plain `SSL Mode=Require` with no `Root Certificate` will connect to anything —
  the API logs a warning outside Development when the string does not validate.
- Change the published port with `WEB_PORT` in `.env`.
- Swagger is proxied at `/swagger` but only responds if you set the API's
  `ASPNETCORE_ENVIRONMENT` to `Development` in `docker-compose.yml`.
- The SPA's API URL comes from `API_BASE_URL` (default `/api`), written into
  `wwwroot/appsettings.json` at container start — no rebuild needed to repoint it.

```bash
docker compose logs -f api     # follow API logs
docker compose down            # stop
```

## Deploy to the VPS

`deploy.ps1` builds the stack on a Windows PC and runs it on the VPS at
`http://187.127.169.147:8081`, against PostgreSQL on that server (port 5443). First-time setup,
the deploy command, rollback and troubleshooting are in
[deploy/vps/README.md](deploy/vps/README.md).

## Seeded data
- Roles: **Admin**, **Sanathan**.
- New registrations are automatically assigned the **Sanathan** role.
- An administrator account is seeded with the credential `admin`, but it ships **locked** — its
  stored hash verifies against nothing, so it cannot be signed in to until you open it.

### Opening the administrator account

Set `Admin__InitialPassword` in the environment and start the API. It must satisfy the same
password policy as everyone else (at least 10 characters, and not an obvious one). It is
applied **once**, and only while the account is still locked, so leaving the variable set cannot
reset a password you later change, and removing it cannot lock you out.

```bash
Admin__InitialPassword='<a strong passphrase>'
```

After that, rotate it in the app: `POST /api/auth/change-password` with a bearer token
(`currentPassword`, `newPassword`, `confirmNewPassword`).

> This account previously shipped with the password `admin`, documented here, on a public
> repository — one unauthenticated request to full administrator. The `LockSeededAdminAccount`
> migration overwrites that hash on every existing database, **including production**, the next
> time the API starts. If you were relying on `admin`/`admin`, set `Admin__InitialPassword`
> **before** deploying, or you will have no way in.

### Media links expire

The four endpoints that stream bytes — deity images, chant audio, wallpapers and their download —
are `[AllowAnonymous]` because an `<img>`, an `<audio>` and a download link cannot carry a bearer
token. That made the URL alone a capability that never expired and could not be withdrawn.

They now require a ticket in the `t` query parameter, issued by `GET /api/media/ticket` to any
signed-in caller. The ticket is HMAC'd with a key derived from the JWT secret, so rotating that
secret invalidates every outstanding media URL, and it is valid for the current six-hour window and
the previous one.

**The window length is a trade, not a number to minimise.** The ticket is part of the URL and
therefore part of the HTTP cache key, so each rotation costs a full re-download of every visible
image — on phones. Six hours buys "bounded rather than forever" at four rotations a day. Set
`Media__RequireTicket=false` to turn the requirement off without a redeploy if a rollout goes wrong;
the client sends the ticket either way, so the URL shape does not change when you flip it.

One consequence worth knowing: an administrator previewing something they have just deactivated
sees a placeholder, because the endpoints serve published rows only and the ticket carries no
privilege bit. Giving it one would split the cache per role, which is a poor trade for a preview.

### Access Rights are enforced at the endpoint

The role-by-module matrix used to decide only which links appeared in the menu; every API endpoint
was gated by nothing finer than `[Authorize]`, so a role denied the Deities form could still read
`GET /api/deities` by asking for it. Writes were already closed by `[Authorize(Roles = "Admin")]` —
it is the reads this shuts.

Each endpoint now declares its form with `[RequiresModule(ModuleCodes.X)]`, or `[ModuleExempt]` for
the handful that belong to no form: the menu itself, the notification bell, and the caller's own
data (profile, favourites, changing your own password). A test fails the build if an endpoint
declares neither. **Default-deny**: an authenticated non-administrator reaching an endpoint that
names no module is refused, so a controller added tomorrow is closed until somebody maps it.
Administrators bypass the check entirely, so a forgotten attribute cannot brick administration.

A module denial answers 403 with `X-Access-Denied: module`, which is how the client tells it from
the role-based 403s that two screens already handle themselves; the app lands on `/access-denied`
rather than the app root, because the root is itself a gated form.

### Sessions

The access token is short-lived and the refresh token is not. A refresh token is stored only as a
SHA-256 hash, is single-use, and is rotated on every exchange; presenting a spent one revokes the
whole family it belongs to, because a replay and a theft look identical from the server's side.

Two things end a session before its tokens expire, both enforced per request against
`Users.TokensValidFromUtc`:

- **Changing a password** revokes every token the account holds, then hands the device that asked a
  fresh pair — so the seeker who took the precaution is not signed out by it, and every other
  device is.
- **Closing an account** (`PUT /api/users/{id}/status`) does the same and refuses sign-in. An
  administrator cannot close their own account or the built-in one.

`JwtSettings__RefreshTokenDays` sets how long a refresh token lives (30 by default). Shortening
`JwtSettings__ExpiryMinutes` is now safe — the client renews in the background — and is worth doing:
the shorter it is, the less a stolen access token is worth.

### Sign in with Google

A seeker can sign in with a Google account as well as with email-or-mobile + password. It is free:
Google charges nothing for Sign in with Google, the app needs only a Google Cloud project (no
billing account, no Firebase), and apps that request nothing beyond `openid email profile` do not
have to go through Google's OAuth verification.

**How it works.** The client obtains a Google ID token and posts it to `POST /api/auth/google`. The
API verifies the token's signature, issuer, expiry and, crucially, its audience against
`Google:ClientIds` (a token minted for some other site's OAuth client is refused), then answers
with one of three outcomes:

| Outcome | When | What the client does |
|---|---|---|
| `SignedIn` | the Google account is already connected | stores the session; done |
| `RegistrationRequired` | nobody has this email yet | opens the registration form with the email locked and the name pre-filled; the seeker adds mobile, seeker name, region and **a password, chosen once**; `POST /api/auth/google/register` creates the account, connects Google and signs the seeker in |
| `LinkRequired` | an account with this email exists but is not connected | asks for that account's password **once**; `POST /api/auth/google/link` connects the two and signs in |

After the first time, every Google sign-in is instant, and email + password keeps working for the
same account. Accounts are matched on Google's stable id (`Users.GoogleSubject`), never on the
address, once connected. The password step when linking is deliberate: plain registration never
verifies an email, so the account holding a Gmail address may have been created by somebody who
knew the address but not the inbox, and neither party should be able to walk into the other's
account. The register and link calls carry a ten-minute HMAC ticket (the same construction as the
media ticket) rather than the ID token, so nothing about the sign-in is stored between the two calls.

**Where the button appears.** The website (Google's own button, drawn by Google Identity Services,
which the login page loads on demand) and the Android app (the system account sheet, through
Credential Manager, because Google no longer lets a new Android app run the OAuth redirect through
a browser). **Not the iOS app**: App Store guideline 4.8 says an app that offers Google sign-in must
also offer an equivalent login that collects only name and email and lets the user hide their
address, and our registration asks for a mobile number, so it does not qualify. Adding Sign in with
Apple lifts that restriction and is the natural next step.

**Setting it up** (Google Cloud Console, all free; the project lives in the company Google account, sbstechnolabs@gmail.com, not a personal one):

1. *APIs & Services → OAuth consent screen*: External, app name, support and developer emails,
   scopes `openid email profile`, then **Publish to production** (otherwise it is capped at 100
   test users). Brand verification is optional and only affects whether your logo shows.
2. *Credentials → Create OAuth client ID → Web application*: authorised JavaScript origins
   `http://localhost:7001`, `http://localhost:7002` and your deployed origin (for example
   `https://enityasannidhi.com`). No redirect URIs are needed. **Its client id is the
   one value used everywhere.**
3. *Create OAuth client ID → Android*: package name `com.sanathana.companion` and the SHA-1 of the
   signing certificate: the debug keystore now
   (`keytool -list -v -keystore %USERPROFILE%\.android\debug.keystore -alias androiddebugkey -storepass android`),
   the Play App Signing key before release. Nothing from this client goes into the code; it is how
   Google knows this APK may ask.
4. Configure the id: API `Google__ClientIds__0` (Render, compose via `GOOGLE_CLIENT_ID`, or
   `appsettings.Development.json`); web `GoogleClientId` in `App.Web/wwwroot/appsettings.json`
   (Docker and Render write it from `GOOGLE_CLIENT_ID` at container start); Android
   `GoogleServerClientId` in `App.Mobile/Resources/Raw/appsettings.json` (a rebuild, like every
   mobile setting). Leaving any of them empty hides the button on that client, and the API logs a
   warning and answers 401 while its own list is empty.

### Before deploying `NormalizeUserCredentials`

This migration lower-cases every email and reduces every mobile number to its digits, then makes
the mobile number unique. Where two accounts would collide it changes nothing and **aborts**, and
because `Migrate()` runs outside the start-up try/catch an abort is a failed boot, not a skipped
step. Check first:

```sql
SELECT lower(btrim("Email")) AS credential, count(*) FROM "Users"
 GROUP BY 1 HAVING count(*) > 1
UNION ALL
SELECT regexp_replace("MobileNumber", '[^0-9]', '', 'g'), count(*) FROM "Users"
 GROUP BY 1 HAVING count(*) > 1;
```

Anything this returns has to be merged or removed by hand — the migration will not pick a winner
between two real accounts. The reverse migration drops the constraint but cannot restore the
original casing or punctuation.

## API endpoints
| Method | Route | Auth | Purpose |
|---|---|---|---|
| POST | `/api/auth/register` | anon | Register (FullName, Email, MobileNumber, Password, ConfirmPassword, SeekerName?) |
| POST | `/api/auth/login` | anon | Login with email-or-mobile + password → access token + refresh token |
| POST | `/api/auth/google` | anon | Sign in with a Google ID token → `SignedIn` (session), `RegistrationRequired` or `LinkRequired` (ticket) |
| POST | `/api/auth/google/register` | anon | Complete registration with the ticket (FullName, MobileNumber, Password, ConfirmPassword, SeekerName?, RegionId?) → session |
| POST | `/api/auth/google/link` | anon | Connect Google to the existing account with the ticket + its password → session |
| POST | `/api/auth/refresh` | anon | Exchange a refresh token for a fresh pair |
| POST | `/api/auth/logout` | anon | Revoke the refresh-token family (always 204) |
| PUT  | `/api/users/{id}/status` | Admin | Open or close an account |
| GET  | `/api/dashboard` | Bearer | Protected placeholder dashboard |
| GET  | `/api/calendar/month?year&month&regionId` | Bearer or guest | One month: tithi, moon, observances, festivals (with their deities), weekday deities, day reading, and the caller's marks |
| GET  | `/api/calendar/events?from&to` | Bearer | The seeker's marks in a range, yearly repeats expanded |
| POST / PUT / DELETE | `/api/calendar/events[/{id}]` | Bearer | Add, change or remove one of the seeker's own marks |

## Ads

The Android app can show Google AdMob ads; the web app never does, and the iPhone app shows none
until it has an AdMob binding (`NoAdService`). Where an ad may go is fixed in code; whether each
place shows one, which format, and which ad unit is configured at **Configuration → Ad Config**.

The six formats the Google Mobile Ads SDK serves are seeded as master data in `AdFormats`, each
carrying Google's own placement rule:

| Format | Full screen | Rule that governs it |
|---|---|---|
| Banner | no | Keep clear of anything tappable — adjacent controls cause the accidental clicks that get ad serving disabled |
| Interstitial | yes | Natural breaks only. Never on launch or exit, never back-to-back, at most one per two actions |
| Native | no | Must be labelled as an ad and must not look like app content the seeker can act on |
| Rewarded | yes | The seeker opts in first and is told what they get |
| Rewarded Interstitial | yes | Needs an intro screen offering a way out |
| App Open | yes | The **only** format allowed at launch; an interstitial there is a policy breach |

They are seeded rather than an enum so the guidance is queryable and translatable, and they are not
creatable from the form — a seventh format would be one the SDK cannot render. Deactivating one
withdraws it from the picker.

The places are `AdSlots` on the server and `AdSlotCodes` in the app (a test holds the two
together), each seeded as one `AdPlacement` row with a **single** `AdFormatId` and switched on, so
turning on **Show Ads at All** is the one step to start testing:

| Code | Where | Format |
|---|---|---|
| `appLaunch` | Full screen while the app opens, once per launch, only within 12 s of start and if it loads within 4 s; never over the consent screen | App Open |
| `homeFeed` | Home page, after the prayers and before the chant categories | Banner 320x100 |
| `sadhanaComplete` | Under the "mala complete" summary and its buttons | Banner 300x250 |
| `sadhanaList` | Foot of the Sadhana list | Banner 320x50 |
| `calendar` | Foot of the Calendar | Banner 320x50 |

Deliberately none on the japa screen (the whole screen counts chants), the puja steps or any page
read aloud. A place offers only the formats it can draw, so a banner's spot cannot be given a
full-screen ad. Switching a place off keeps its format and units for switching it back on.

Ads ship **off**, with `UseTestAds` **on**. Test mode substitutes Google's public test ad units for
whatever is configured, in every place, including those with no unit entered yet. Clicking your own
live ads is the usual way an AdMob account gets suspended. Ad unit IDs are not secrets and live in
the database, so a place can be repointed without a store release. The AdMob **App ID** cannot: the
SDK reads it from the manifest at start-up, so it is `AdMobAndroidAppId` in `App.Mobile.csproj`
(Google's test App ID until the real one is entered; a Release build warns while it is). Testers'
phones go in `AdMobConfig.TestDeviceIds` to get test ads even when real ones are on.

`GET /api/ads/slots?platform=Android|iOS` (signed-in seekers only) answers every place at once,
resolved server-side: the master switch, the place's switch and format, test mode, the platform's
unit, and the seeker. Nobody gets an ad before accepting Privacy Notice v3
(`PrivacyNotice.AdsIntroducedVersion`), the first that says there are ads; guests get none. The app
keeps the answer for 15 minutes (`AdState`), so a place switched off stops showing within that time.
Premium (no ads at all) is not built yet; `AdConfigService.GetSlotsAsync` marks where it goes.

On the phone every request is for non-personalised ads rated G, and the SDK is not started until an
ad is due. A banner is a native `AdView` laid over the WebView at its placeholder's position
(`AdSlot.razor`, `adslot.js`, `AndroidAdService`): it scrolls with the page natively, is clipped
between the top bar and the bottom navigation, and hides while a sheet or dialog covers it. The
placeholder reserves the ad's height and collapses when no ad can be had.

## Building the mobile heads locally

`net10.0-ios` and `net10.0-windows10.0.19041.0` build with nothing extra on Windows.

**Android needs JDK 21 specifically** — not the newest one. The .NET 10 Android head refuses
anything else outright:

```
error XA0030: Building with JDK version `23.0.1` is not supported. Please install JDK version `21.0`.
```

Having a newer JDK on the machine does not help and is in fact the usual cause. Install Temurin 21
(the same distribution CI uses) and point the build at it explicitly rather than relying on `$PATH`,
which is likely to find whichever JDK is newest:

```bash
dotnet build FrontEnd/App.Mobile/App.Mobile.csproj -c Release -f net10.0-android -p:JavaSdkDirectory="$JDK21_HOME" -p:AndroidSdkDirectory="$ANDROID_SDK"
```

That produces a signed `.apk` and a Play Store `.aab` under
`FrontEnd/App.Mobile/bin/Release/net10.0-android/`. The current build is also kept at
`artifacts/android/SanathanCompanion-1.1.0-release.apk` (with the Play `.aab` beside it) so it is easy to find and hand to someone;
`artifacts/` is gitignored, because a 36 MB binary per rebuild would outweigh the whole source tree
in history.

> **Release signing.** When `%USERPROFILE%\.android\nityasannidhi-upload.keystore` exists (alias
> `upload`, password in the `.keystore.pass` and `.keystore.keypass` files beside it, all git-ignored), a Release Android build
> is signed with that Play upload key automatically; see `NsUploadKeystore` in `App.Mobile.csproj`.
> Without it MSBuild falls back to the Android debug certificate (`CN=Android Debug`), which installs
> and runs on a device but Google Play refuses. The keystore and its password live only in the
> developer's profile and the company password manager, never in the repo. Google Play re-signs the
> store build with its own App Signing key; its SHA-1 (Play Console → Setup → App signing) and the
> upload key's SHA-1 both need an Android OAuth client in the Google Cloud project, or Sign in with
> Google fails on those builds with developer error 10.

On Linux CI the framework has to be selected with `-p:TargetFrameworks=net10.0-android` rather than
`-f`: workload resolution reads the whole `TargetFrameworks` list during evaluation, so `-f` alone
still demands the iOS pack, which has no Linux build.

## Tests and CI
- Backend: `dotnet test BackEnd/Sanathana.Companion.slnx` — seeding, register/login, JWT, BCrypt,
  the password and credential policy, the HTML sanitizer, menu/platform filtering, localization.
- Frontend: `dotnet test FrontEnd/App.Tests` — request validation, the API route table, the auth
  pipeline, geolocation precision, the mobile bottom-navigation rule.

Stop the API before running the backend suite: `dotnet test` cannot overwrite the DLLs a running
`Sanathana.Companion.Api` holds open.

`.github/workflows/ci.yml` runs both suites, publishes App.Web the way the deploy image does, and
compiles the Android head, on every push and pull request to `main` and `development`. It exists
because `render.yaml` deploys straight off a commit, so before it the first thing that built a
pushed branch was production. Make **Backend**, **Web** and **Security checks** required; leave
**Mobile (Android head)** and **Mobile (iOS head)** advisory until SDK provisioning on hosted
runners has proven itself. `global.json` pins the SDK so the runner and your machine cannot drift
apart.

**Mobile (iOS head)** runs on `macos-latest`, and it is the only place iOS is genuinely built —
Xcode ships the iOS SDK, the codesign toolchain and the simulator, and runs on nothing but macOS.
A Windows checkout can compile the shared UI for iOS and stop there. The job compiles the head and
uploads a **simulator `.app`** as a build artifact, which needs no Apple certificate and opens in
Xcode’s Simulator. A device `.ipa` is deliberately not built: it needs a Developer certificate and
a provisioning profile in the runner keychain, which belongs in a release workflow with real
secrets, not a CI check. The exact `dotnet publish` line for that is written out in a comment at
the end of the job.

The exact test counts are deliberately not written here — they were wrong within a month last
time. The workflow is the thing that knows.
