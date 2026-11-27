using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tazkarti.API.DTOs.Common;
using Tazkarti.API.DTOs.Events;

namespace Tazkarti.API.Controllers;

/// <summary>Public events catalog (no login required).</summary>
[ApiController]
[Route("api/events")]
[AllowAnonymous]
[Produces("application/json")]
public class EventsController : ControllerBase
{
    // TODO: inject IEventService

    /// <summary>Search, filter and page through active events, sorted by date.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<EventSummaryDto>), StatusCodes.Status200OK)]
    public ActionResult<PagedResult<EventSummaryDto>> GetEvents([FromQuery] EventQueryParameters query)
        => StatusCode(StatusCodes.Status501NotImplemented);

    /// <summary>Get one active event. Inactive events return 404.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(EventDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public ActionResult<EventDetailDto> GetEvent(int id)
        => StatusCode(StatusCodes.Status501NotImplemented);

    /// <summary>Get the seat map of an active event, ordered by row then seat number.</summary>
    [HttpGet("{id:int}/seats")]
    [ProducesResponseType(typeof(List<SeatDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public ActionResult<List<SeatDto>> GetSeats(int id)
        => StatusCode(StatusCodes.Status501NotImplemented);
}
