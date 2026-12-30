
namespace BuildingBlocks.Shared.Mapping
{
    public static class MapperExtensions
    {

        public static TDto? MapWith<TEntity, TDto>(this TEntity? entity, IMapper<TEntity, TDto> mapper) where TEntity : class  where TDto : class
        {
            return mapper.ToDTO(entity);
        }

        public static List<TDto> MapWith<TEntity, TDto>(this IEnumerable<TEntity>? entities, IMapper<TEntity, TDto> mapper)where TEntity : class where TDto : class
        {
            return mapper.ToDTOList(entities);
        }
    }
}