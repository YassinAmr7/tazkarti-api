namespace Tazkarti.API.DTOs.Admin;

public class AdminStatsDto
{
    public decimal TotalRevenue { get; set; }

    public int ConfirmedBookings { get; set; }
    public int CancelledBookings { get; set; }

    public int TicketsSold { get; set; }

    public int TotalEvents { get; set; }
    public int ActiveEvents { get; set; }
    public int TotalClients { get; set; }

    public double OverallOccupancyRate { get; set; }

    public List<EventStatsDto> EventBreakdown { get; set; } = [];
}
