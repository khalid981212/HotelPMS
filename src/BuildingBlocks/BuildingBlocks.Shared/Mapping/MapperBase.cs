
namespace BuildingBlocks.Shared.Mapping
{

    public interface IMapper<TEntity, TDto>   where TEntity : class where TDto : class
    {
        TDto? ToDTO(TEntity? entity);
        List<TDto> ToDTOList(IEnumerable<TEntity>? entities);
    }


    public interface ICreateMapper<TCreateDto, TEntity> where TCreateDto : class  where TEntity : class
    {
        TEntity ToEntity(TCreateDto dto);
    }


    public interface IUpdateMapper<TUpdateDto, TEntity> where TUpdateDto : class  where TEntity : class
    {
        TEntity ApplyUpdate(TUpdateDto dto, TEntity entity);
    }
}


namespace BuildingBlocks.Shared.Mapping
{
  
    public abstract class MapperBase<TEntity, TDto> : IMapper<TEntity, TDto> where TEntity : class where TDto : class
    {
        public abstract TDto? ToDTO(TEntity? entity);

        public virtual List<TDto> ToDTOList(IEnumerable<TEntity>? entities)
        {
            if (entities is null)
                return new List<TDto>();

            var result = new List<TDto>();
            foreach (var entity in entities)
            {
                var dto = ToDTO(entity);
                if (dto is not null)
                    result.Add(dto);
            }
            return result;
        }
    }
}