using System.Security.Claims;
using Verisoft.Core.Authentication;
using Microsoft.AspNetCore.Http;
using Verisoft.DemoApi.Application.Services.Interfaces;
using Verisoft.DemoApi.Common.Entities;
using Verisoft.DemoApi.Common.Repositories;

namespace Verisoft.DemoApi.Application.Services;

public class IdentityService(IHttpContextAccessor contextAccessor, IUserRepository userRepository, ICurrentActor actor) : IIdentityService
{
    public async Task<UserEntity> GetCurrentUser()
    {
        var identity = contextAccessor.HttpContext?.User;
        var email = identity?.FindFirst(ClaimTypes.Email)?.Value ?? identity?.FindFirst("email")?.Value;
        if (!actor.IsUser || identity?.Identity?.IsAuthenticated != true || string.IsNullOrWhiteSpace(email))
        {
            throw new UnauthorizedAccessException("An authenticated user with an email claim is required.");
        }

        var user = await userRepository.GetUserByEmail(email);
        if (user == null)
        {
            throw new Exception($"User with mail: {email} not found");
        }

        return user;
    }
}
