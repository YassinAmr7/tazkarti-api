using Tazkarti.API.DTOs.Common;
using Tazkarti.API.DTOs.Events;

namespace Tazkarti.API.Services.Interfaces;

public interface IEventService
{
    Task<PagedResult<EventSummaryDto>> GetEventsAsync(EventQueryParameters query);
    Task<EventDetailDto> GetEventByIdAsync(int eventId);
    Task<List<SeatDto>> GetSeatsAsync(int eventId);
}
