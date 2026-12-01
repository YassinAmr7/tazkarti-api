using Tazkarti.API.DTOs.Admin;
using Tazkarti.API.DTOs.Common;
using Tazkarti.API.DTOs.Events;

namespace Tazkarti.API.Services.Interfaces;

public interface IAdminEventService
{
    Task<PagedResult<AdminEventDto>> GetEventsAsync(AdminEventQueryParameters query);
    Task<AdminEventDto> GetEventByIdAsync(int eventId);
    Task<AdminEventDto> CreateEventAsync(EventCreateDto dto);
    Task<AdminEventDto> UpdateEventAsync(int eventId, EventUpdateDto dto);
    Task<AdminEventDto> SetStatusAsync(int eventId, EventStatusUpdateDto dto);
}