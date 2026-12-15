using App.Core.Models;
using App.Core.Services;

namespace App.Core.Auth;

/// <summary>
/// Stamps X-Platform on every API request, so the server's session and page-visit logs can say
/// which device family a sign-in came from. Informational only: nothing authorizes on it. Also says
/// which Privacy Notice this build shows, so the server asks for consent to that one at most.
/// </summary>
public class PlatformHeaderHandler : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        request.Headers.TryAddWithoutValidation(ClientPlatform.Header, ClientPlatform.Name);
        request.Headers.TryAddWithoutValidation(PrivacyNoticeInfo.Header, PrivacyNoticeInfo.CurrentVersion.ToString());
        return base.SendAsync(request, cancellationToken);
    }
}
