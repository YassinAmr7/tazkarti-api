using Tazkarti.API.DTOs.Common;

namespace Tazkarti.API.DTOs.Events;

public class EventQueryParameters : PaginationParameters
{
    public string? Search { get; set; }

    public DateTime? StartDate { get; set; }

    public DateTime? EndDate { get; set; }
}
