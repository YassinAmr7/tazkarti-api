using Tazkarti.API.Models.Entities;

namespace Tazkarti.API.Services.Interfaces;

public interface ITokenService
{
    (string Token, DateTime ExpiresAt) CreateToken(User user);
}
