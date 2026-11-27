using Tazkarti.API.DTOs.Bookings;

namespace Tazkarti.API.DTOs.Admin;

public class AdminBookingDto : BookingResponseDto
{
    public int UserId { get; set; }
    public string ClientName { get; set; } = string.Empty;
    public string ClientEmail { get; set; } = string.Empty;
}
