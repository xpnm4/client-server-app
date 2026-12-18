using EventHub.Application.DTOs;
using EventHub.Domain.Entities;

namespace EventHub.Application.Interfaces;

public interface IJwtTokenService
{
    AccessTokenResult GenerateAccessToken(User user);
}
