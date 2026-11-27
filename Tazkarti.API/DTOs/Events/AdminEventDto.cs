namespace Tazkarti.API.DTOs.Events;

public class AdminEventDto : EventDetailDto
{
    public bool HasBookings { get; set; }
    public int ConfirmedBookings { get; set; }
}
