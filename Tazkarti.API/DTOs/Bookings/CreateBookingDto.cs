using System.ComponentModel.DataAnnotations;

namespace Tazkarti.API.DTOs.Bookings;

public class CreateBookingDto
{
    [Range(1, int.MaxValue)]
    public int EventId { get; set; }

    [Required, MinLength(1), MaxLength(10)]
    public List<int> SeatIds { get; set; } = [];
}
