using Microsoft.AspNetCore.Antiforgery;
using TaskBoard.Contracts;
using TaskBoard.Server.Infrastructure;

namespace TaskBoard.Server.Features.Antiforgery;

public sealed class AntiforgeryFeature : IFeature
{
    public void MapEndpoints(IEndpointRouteBuilder app) =>
        app.MapGet(ApiRoutes.AntiforgeryToken, (IAntiforgery antiforgery, HttpContext context) =>
                new AntiforgeryToken(
                    AntiforgeryProtection.HeaderName, antiforgery.GetAndStoreTokens(context).RequestToken!))
            // The sign-in request itself needs a token.
            .AllowAnonymous();
}
