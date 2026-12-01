using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tazkarti.API.DTOs.Common;
using Tazkarti.API.DTOs.Events;
using Tazkarti.API.Services.Interfaces;

namespace Tazkarti.API.Controllers;

/// <summary>Admin event management: list, create, edit, deactivate. Admin role only.</summary>
[ApiController]
[Route("api/admin/events")]
[Authorize(Roles = "Admin")]
[Produces("application/json")]
public class AdminEventsController : ControllerBase
{
    private readonly IAdminEventService _adminEventService;

    public AdminEventsController(IAdminEventService adminEventService)
    {
        _adminEventService = adminEventService;
    }

    /// <summary>All events, including inactive ones.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<AdminEventDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<AdminEventDto>>> GetEvents([FromQuery] AdminEventQueryParameters query)
    {
        return Ok(await _adminEventService.GetEventsAsync(query));
    }

    /// <summary>One event (active or not), for the edit form.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(AdminEventDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AdminEventDto>> GetEvent(int id)
    {
        return Ok(await _adminEventService.GetEventByIdAsync(id));
    }

    /// <summary>Create an event and generate its seat map automatically.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(AdminEventDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AdminEventDto>> CreateEvent(EventCreateDto dto)
    {
        AdminEventDto created = await _adminEventService.CreateEventAsync(dto);
        return CreatedAtAction(nameof(GetEvent), new { id = created.EventId }, created);
    }

    /// <summary>Edit an event. Changing the layout returns 409 once bookings exist.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(AdminEventDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AdminEventDto>> UpdateEvent(int id, EventUpdateDto dto)
    {
        return Ok(await _adminEventService.UpdateEventAsync(id, dto));
    }

    /// <summary>Deactivate or reactivate an event.</summary>
    [HttpPatch("{id:int}/status")]
    [ProducesResponseType(typeof(AdminEventDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AdminEventDto>> UpdateEventStatus(int id, EventStatusUpdateDto dto)
    {
        return Ok(await _adminEventService.SetStatusAsync(id, dto));
    }
}
