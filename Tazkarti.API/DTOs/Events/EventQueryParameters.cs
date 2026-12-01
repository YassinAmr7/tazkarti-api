using Tazkarti.API.DTOs.Common;
using Tazkarti.API.Models.Enums;

namespace Tazkarti.API.DTOs.Events;

public class EventQueryParameters : PaginationParameters
{
    public string? Search { get; set; }

    public EventCategory? Category { get; set; }

    public DateTime? StartDate { get; set; }

    public DateTime? EndDate { get; set; }
}
