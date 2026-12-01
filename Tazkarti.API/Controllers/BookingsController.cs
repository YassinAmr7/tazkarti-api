using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tazkarti.API.Common;
using Tazkarti.API.DTOs.Bookings;
using Tazkarti.API.DTOs.Common;
using Tazkarti.API.Services.Interfaces;

namespace Tazkarti.API.Controllers;

/// <summary>Seat reservations, booking history and cancellations.</summary>
[ApiController]
[Route("api/bookings")]
[Authorize]
[Produces("application/json")]
public class BookingsController : ControllerBase
{
    private readonly IBookingService _bookingService;

    public BookingsController(IBookingService bookingService)
    {
        _bookingService = bookingService;
    }

    /// <summary>Reserve one or more seats. The total price is computed on the server.</summary>
    [HttpPost]
    [Authorize(Roles = "Client")]
    [ProducesResponseType(typeof(BookingResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BookingResponseDto>> CreateBooking(CreateBookingDto dto)
    {
        BookingResponseDto booking = await _bookingService.CreateBookingAsync(User.GetUserId(), dto);
        return CreatedAtAction(nameof(GetBooking), new { id = booking.BookingId }, booking);
    }

    /// <summary>The logged-in client's bookings, newest first.</summary>
    [HttpGet("my")]
    [Authorize(Roles = "Client")]
    [ProducesResponseType(typeof(PagedResult<BookingResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<BookingResponseDto>>> GetMyBookings([FromQuery] BookingQueryParameters query)
    {
        return Ok(await _bookingService.GetMyBookingsAsync(User.GetUserId(), query));
    }

    /// <summary>One booking (ticket details). Clients see only their own; admins see any.</summary>
    [HttpGet("{id:int}")]
    [Authorize(Roles = "Client,Admin")]
    [ProducesResponseType(typeof(BookingResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BookingResponseDto>> GetBooking(int id)
    {
        bool isAdmin = User.IsInRole("Admin");
        return Ok(await _bookingService.GetBookingByIdAsync(id, User.GetUserId(), isAdmin));
    }

    /// <summary>Cancel a confirmed booking and free its seats. Clients can cancel only their own; admins can cancel any.</summary>
    [HttpPatch("{id:int}/cancel")]
    [Authorize(Roles = "Client,Admin")]
    [ProducesResponseType(typeof(BookingResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BookingResponseDto>> CancelBooking(int id)
    {
        bool isAdmin = User.IsInRole("Admin");
        return Ok(await _bookingService.CancelBookingAsync(id, User.GetUserId(), isAdmin));
    }
}
