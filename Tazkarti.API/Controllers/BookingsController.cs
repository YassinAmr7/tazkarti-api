using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tazkarti.API.DTOs.Bookings;
using Tazkarti.API.DTOs.Common;

namespace Tazkarti.API.Controllers;

/// <summary>Seat reservations, booking history and cancellations.</summary>
[ApiController]
[Route("api/bookings")]
[Authorize]
[Produces("application/json")]
public class BookingsController : ControllerBase
{
    // TODO: inject IBookingService

    /// <summary>Reserve one or more seats. The total price is computed on the server.</summary>
    [HttpPost]
    [Authorize(Roles = "Client")]
    [ProducesResponseType(typeof(BookingResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public ActionResult<BookingResponseDto> CreateBooking(CreateBookingDto dto)
        => StatusCode(StatusCodes.Status501NotImplemented);

    /// <summary>The logged-in client's bookings, newest first.</summary>
    [HttpGet("my")]
    [Authorize(Roles = "Client")]
    [ProducesResponseType(typeof(PagedResult<BookingResponseDto>), StatusCodes.Status200OK)]
    public ActionResult<PagedResult<BookingResponseDto>> GetMyBookings([FromQuery] BookingQueryParameters query)
        => StatusCode(StatusCodes.Status501NotImplemented);

    /// <summary>One booking (ticket details). Clients see only their own; admins see any.</summary>
    [HttpGet("{id:int}")]
    [Authorize(Roles = "Client,Admin")]
    [ProducesResponseType(typeof(BookingResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public ActionResult<BookingResponseDto> GetBooking(int id)
        => StatusCode(StatusCodes.Status501NotImplemented);

    /// <summary>Cancel a confirmed booking and free its seats. Clients can cancel only their own; admins can cancel any.</summary>
    [HttpPatch("{id:int}/cancel")]
    [Authorize(Roles = "Client,Admin")]
    [ProducesResponseType(typeof(BookingResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public ActionResult<BookingResponseDto> CancelBooking(int id)
        => StatusCode(StatusCodes.Status501NotImplemented);
}
