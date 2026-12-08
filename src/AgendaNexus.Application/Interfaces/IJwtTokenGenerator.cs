using AgendaNexus.Domain.Entities;

namespace AgendaNexus.Application.Interfaces;

public interface IJwtTokenGenerator
{
    (string Token, DateTime ExpiresAt) GenerateToken(User user);
}
