using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace ActorApi.Api.Auth;

/// <summary>
/// Assignment-only handler: accepts any non-empty "Authorization: Bearer {token}"
/// header without validating the token's contents or signature.
/// Keeps the API protected (callers must supply a token) while remaining
/// compatible with both JWT and opaque tokens issued by the Splitit sandbox.
/// </summary>
public sealed class AnyBearerAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public AnyBearerAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder) { }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var authHeader = Request.Headers.Authorization.ToString();

        if (string.IsNullOrWhiteSpace(authHeader) ||
            !authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return Task.FromResult(AuthenticateResult.NoResult());

        var token = authHeader["Bearer ".Length..].Trim();

        if (string.IsNullOrWhiteSpace(token))
            return Task.FromResult(AuthenticateResult.NoResult());

        var identity  = new ClaimsIdentity([new Claim(ClaimTypes.Name, "bearer-user")], Scheme.Name);
        var principal = new ClaimsPrincipal(identity);
        var ticket    = new AuthenticationTicket(principal, Scheme.Name);

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
