using ClinicApp.Shared.Pagination;
using Microsoft.EntityFrameworkCore;

namespace ClinicApp.Shared.Extensions
{
    public static class PaginationExt
    {
        public static async Task<PagedResult<T>> ToPagedListAsync<T>(
            this IQueryable<T> query, 
            int pageNumber, 
            int pageSize, 
            CancellationToken cancellationToken = default)
        {
            var totalCount = await query.CountAsync(cancellationToken);

            var items = await query
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            return new PagedResult<T>
            {
                Items = items,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        public static async Task<PagedResult<T>> ToPagedListAsync<T>(
            this IQueryable<T> query,
            PagedRequest request,
            CancellationToken cancellationToken = default)
        {
            return await query.ToPagedListAsync(request.PageNumber, request.PageSize, cancellationToken);
        }
    }
}
