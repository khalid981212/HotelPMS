using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace BuildingBlocks.Domain
{
    public static class PaginationHelper
    {
        public static async Task<PagedResult<T>> CreateAsync<T>(IQueryable<T> source, int pageNumber, int pageSize)
        {
            if (pageNumber < 1)
            {
                pageNumber = 1;
            }

            if (pageSize < 1)
            {
                pageSize = 1;
            }

            var result = new PagedResult<T>();
            result.PageNumber = pageNumber;
            result.PageSize = pageSize;
            result.TotalItems = await source.CountAsync();
            result.Items = await source.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync();
            return result;
        }
    }
}