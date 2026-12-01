using System.ComponentModel.DataAnnotations;
using Tazkarti.API.Models.Enums;

namespace Tazkarti.API.DTOs.Events;

public class EventUpdateDto
{
    [Required, StringLength(150, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(1000)]
    public string Description { get; set; } = string.Empty;

    [Required, StringLength(150)]
    public string Location { get; set; } = string.Empty;

    [StringLength(2048)]
    public string? ImageUrl { get; set; }

    [Required]
    public EventCategory? Category { get; set; }

    [Required]
    public DateTime EventDate { get; set; }

    [Range(0.01, 99_999_999.99)]
    public decimal TicketPrice { get; set; }

    [Range(1, 26)]
    public int TotalRows { get; set; }

    [Range(1, 100)]
    public int SeatsPerRow { get; set; }
}
