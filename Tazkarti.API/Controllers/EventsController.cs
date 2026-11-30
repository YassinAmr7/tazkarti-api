using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tazkarti.API.DTOs.Common;
using Tazkarti.API.DTOs.Events;
using Tazkarti.API.Services.Interfaces;

namespace Tazkarti.API.Controllers;

/// <summary>Public events catalog (no login required).</summary>
[ApiController]
[Route("api/events")]
[AllowAnonymous]
[Produces("application/json")]
public class EventsController : ControllerBase
{
    private readonly IEventService _eventService;

    public EventsController(IEventService eventService)
    {
        _eventService = eventService;
    }

    /// <summary>Search, filter and page through active events, sorted by date.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<EventSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<EventSummaryDto>>> GetEvents([FromQuery] EventQueryParameters query)
    {
        return Ok(await _eventService.GetEventsAsync(query));
    }

    /// <summary>Get one active event. Inactive events return 404.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(EventDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EventDetailDto>> GetEvent(int id)
    {
        return Ok(await _eventService.GetEventByIdAsync(id));
    }

    /// <summary>Get the seat map of an active event, ordered by row then seat number.</summary>
    [HttpGet("{id:int}/seats")]
    [ProducesResponseType(typeof(List<SeatDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<SeatDto>>> GetSeats(int id)
    {
        return Ok(await _eventService.GetSeatsAsync(id));
    }
}
