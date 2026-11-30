using Tazkarti.API.Common;
using Tazkarti.API.Models.Entities;

namespace Tazkarti.API.Services.Interfaces;

public interface ITokenService
{
    JwtToken CreateToken(User user);
}
