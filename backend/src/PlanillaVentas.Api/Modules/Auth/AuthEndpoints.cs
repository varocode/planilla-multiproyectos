using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using PlanillaVentas.Api.Shared.Contracts;

namespace PlanillaVentas.Api.Modules.Auth;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Auth");

        group.MapPost("/login", LoginAsync)
            .AllowAnonymous();

        return app;
    }

    private static IResult LoginAsync(
        LoginRequest request,
        IIdentityStore identityStore,
        IJwtTokenService jwtTokenService)
    {
        var user = identityStore.ValidateCredentials(request.Username, request.Password);
        if (user is null)
        {
            return Results.Json(
                new ApiError(ErrorCodes.Unauthorized, "Authentication required."),
                statusCode: StatusCodes.Status401Unauthorized);
        }

        var token = jwtTokenService.CreateToken(user);
        return Results.Ok(new AuthTokenResponse(
            token.Token,
            user.UserId,
            user.Role,
            user.ProjectIds,
            token.ExpiresAtUtc));
    }
}
