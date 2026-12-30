namespace BuildingBlocks.Shared.Dtos
{
    // شكلها لازم يبقى كما هو - pagination.js->PagedResult.from() يتعرّف عليها
    // تلقائياً لما ترجع items/page/pageSize/totalCount (camelCase بعد الـ serialization)
    public class PagedResultDto<T>
    {
        public List<T> Items { get; set; } = new();
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
        public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 0;
    }
}
