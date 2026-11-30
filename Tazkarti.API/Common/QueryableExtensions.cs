using Microsoft.EntityFrameworkCore;
using Tazkarti.API.DTOs.Common;

namespace Tazkarti.API.Common;

public static class QueryableExtensions
{
    // the query must already be ordered, otherwise pages are not stable
    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
        this IQueryable<T> query, PaginationParameters paging)
    {
        var totalItems = await query.CountAsync();

        var items = await query
            .Skip((paging.PageNumber - 1) * paging.PageSize)
            .Take(paging.PageSize)
            .ToListAsync();

        return new PagedResult<T>(items, totalItems, paging.PageNumber, paging.PageSize);
    }
}
