using Tazkarti.API.DTOs.Common;
using Tazkarti.API.Models.Enums;

namespace Tazkarti.API.DTOs.Bookings;

public class BookingQueryParameters : PaginationParameters
{
    public BookingStatus? Status { get; set; }
}
