using Tazkarti.API.DTOs.Admin;

namespace Tazkarti.API.Services.Interfaces;

public interface IStatsService
{
    Task<AdminStatsDto> GetStatsAsync();
}
