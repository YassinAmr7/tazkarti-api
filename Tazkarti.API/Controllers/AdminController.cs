using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tazkarti.API.DTOs.Admin;
using Tazkarti.API.DTOs.Common;

namespace Tazkarti.API.Controllers;

/// <summary>Admin portal: booking audit and statistics. Admin role only.</summary>
[ApiController]
[Route("api/admin")]
[Authorize(Roles = "Admin")]
[Produces("application/json")]
public class AdminController : ControllerBase
{
    // TODO: inject IAdminService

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
