using Microsoft.EntityFrameworkCore;

namespace Data.Expressions;

public static class SharedExpressions
{
    public static IQueryable<TEntity> AsNoTracking<TEntity>(this ICollection<TEntity> collection) where TEntity : class, IEntity
    {
        return collection.AsQueryable().AsNoTracking();
    }
}
