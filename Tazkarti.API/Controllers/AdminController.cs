using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tazkarti.API.DTOs.Admin;
using Tazkarti.API.DTOs.Common;
using Tazkarti.API.DTOs.Events;

namespace Tazkarti.API.Controllers;

/// <summary>Admin portal: event management, booking audit and statistics. Admin role only.</summary>
[ApiController]
[Route("api/admin")]
[Authorize(Roles = "Admin")]
[Produces("application/json")]
public class AdminController : ControllerBase
{
    // TODO: inject IEventService and IAdminService

    // /// <summary>All events, including inactive ones.</summary>
    // [HttpGet("events")]
    // [ProducesResponseType(typeof(PagedResult<AdminEventDto>), StatusCodes.Status200OK)]
    // public ActionResult<PagedResult<AdminEventDto>> GetEvents([FromQuery] AdminEventQueryParameters query)
    //     => StatusCode(StatusCodes.Status501NotImplemented);

    // /// <summary>One event (active or not), for the edit form.</summary>
    // [HttpGet("events/{id:int}")]
    // [ProducesResponseType(typeof(AdminEventDto), StatusCodes.Status200OK)]
    // [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    // public ActionResult<AdminEventDto> GetEvent(int id)
    //     => StatusCode(StatusCodes.Status501NotImplemented);

    // /// <summary>Create an event and generate its seat map automatically.</summary>
    // [HttpPost("events")]
    // [ProducesResponseType(typeof(AdminEventDto), StatusCodes.Status201Created)]
    // [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    // public ActionResult<AdminEventDto> CreateEvent(EventCreateDto dto)
    //     => StatusCode(StatusCodes.Status501NotImplemented);

    // /// <summary>Edit an event. Changing the layout returns 409 once bookings exist.</summary>
    // [HttpPut("events/{id:int}")]
    // [ProducesResponseType(typeof(AdminEventDto), StatusCodes.Status200OK)]
    // [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    // [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    // [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    // public ActionResult<AdminEventDto> UpdateEvent(int id, EventUpdateDto dto)
    //     => StatusCode(StatusCodes.Status501NotImplemented);

    // /// <summary>Deactivate or reactivate an event.</summary>
    // [HttpPatch("events/{id:int}/status")]
    // [ProducesResponseType(typeof(AdminEventDto), StatusCodes.Status200OK)]
    // [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    // public ActionResult<AdminEventDto> UpdateEventStatus(int id, EventStatusUpdateDto dto)
    //     => StatusCode(StatusCodes.Status501NotImplemented);

    /// <summary>All bookings across the system, filterable by event, status, client and date.</summary>
    [HttpGet("bookings")]
    [ProducesResponseType(typeof(PagedResult<AdminBookingDto>), StatusCodes.Status200OK)]
    public ActionResult<PagedResult<AdminBookingDto>> GetBookings([FromQuery] AdminBookingQueryParameters query)
        => StatusCode(StatusCodes.Status501NotImplemented);

    /// <summary>Revenue, bookings, tickets sold, occupancy, and a per-event breakdown.</summary>
    [HttpGet("stats")]
    [ProducesResponseType(typeof(AdminStatsDto), StatusCodes.Status200OK)]
    public ActionResult<AdminStatsDto> GetStats()
        => StatusCode(StatusCodes.Status501NotImplemented);
}
