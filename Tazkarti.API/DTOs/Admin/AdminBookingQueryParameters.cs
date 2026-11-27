using Tazkarti.API.DTOs.Common;
using Tazkarti.API.Models.Enums;

namespace Tazkarti.API.DTOs.Admin;

public class AdminBookingQueryParameters : PaginationParameters
{
    public int? EventId { get; set; }
    public BookingStatus? Status { get; set; }

    public string? Search { get; set; }

    public DateTime? StartDate { get; set; }

    public DateTime? EndDate { get; set; }
}
