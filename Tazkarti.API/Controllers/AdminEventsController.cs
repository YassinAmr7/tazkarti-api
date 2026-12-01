using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tazkarti.API.DTOs.Admin;
using Tazkarti.API.DTOs.Events;
using Tazkarti.API.DTOs.Common;
using Tazkarti.API.Services.Interfaces;

namespace Tazkarti.API.Controllers;

[ApiController]
[Route("api/admin/events")]
[Authorize(Roles = "Admin")]
public class AdminEventsController : ControllerBase
{
    private readonly IAdminEventService _service;

    public AdminEventsController(IAdminEventService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] AdminEventQueryParameters query)
        => Ok(await _service.GetEventsAsync(query));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
        => Ok(await _service.GetEventByIdAsync(id));

    [HttpPost]
    public async Task<IActionResult> Create(EventCreateDto dto)
    {
        var created = await _service.CreateEventAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.EventId }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, EventUpdateDto dto)
        => Ok(await _service.UpdateEventAsync(id, dto));

    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> SetStatus(int id, EventStatusUpdateDto dto)
        => Ok(await _service.SetStatusAsync(id, dto));
}