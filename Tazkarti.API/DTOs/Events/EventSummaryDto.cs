using Tazkarti.API.Models.Enums;

namespace Tazkarti.API.DTOs.Events;

public class EventSummaryDto
{
    public int EventId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public EventCategory Category { get; set; }
    public DateTime EventDate { get; set; }
    public decimal TicketPrice { get; set; }
    public int AvailableSeats { get; set; }
}
