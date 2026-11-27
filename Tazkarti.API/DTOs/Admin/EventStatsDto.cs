namespace Tazkarti.API.DTOs.Admin;

public class EventStatsDto
{
    public int EventId { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime EventDate { get; set; }
    public bool IsActive { get; set; }
    public int TotalSeats { get; set; }
    public int BookedSeats { get; set; }

    public double OccupancyRate { get; set; }

    public decimal Revenue { get; set; }

    public int ConfirmedBookings { get; set; }
}
