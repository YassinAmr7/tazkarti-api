namespace Tazkarti.API.DTOs.Events;

public class SeatDto
{
    public int SeatId { get; set; }
    public string RowLabel { get; set; } = string.Empty;
    public int SeatNumber { get; set; }
    public bool IsBooked { get; set; }
}
