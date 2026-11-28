using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Samaipata.Core.Interfaces;

namespace Samaipata.Infrastructure.Repositories;

public class Repository<T> : IRepository<T> where T : class
{
    protected readonly ApplicationDbContext _context;
    protected readonly DbSet<T> _dbSet;

    public Repository(ApplicationDbContext context)
    {
        _context = context;
        _dbSet = context.Set<T>();
    }

    public virtual async Task<T?> GetByIdAsync(Guid id)
    {
        return await _dbSet.FindAsync(id);
    }

    public virtual async Task<IEnumerable<T>> GetAllAsync()
    {
        return await _dbSet.AsNoTracking().ToListAsync();
    }

    public virtual async Task<IEnumerable<T>> FindAsync(Expression<Func<T, bool>> predicate)
    {
        return await _dbSet.Where(predicate).AsNoTracking().ToListAsync();
    }

    public virtual async Task<T> AddAsync(T entity)
    {
        await _dbSet.AddAsync(entity);
        return entity;
    }

    public virtual Task UpdateAsync(T entity)
    {
        _dbSet.Update(entity);
        return Task.CompletedTask;
    }

    public virtual async Task DeleteAsync(Guid id)
    {
        var entity = await GetByIdAsync(id);
        if (entity != null)
        {
            _dbSet.Remove(entity);
        }
    }

    public virtual async Task<IEnumerable<T>> FindIgnoringFiltersAsync(Expression<Func<T, bool>> predicate)
    {
        return await _dbSet.IgnoreQueryFilters().Where(predicate).AsNoTracking().ToListAsync();
    }

    public virtual async Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null)
    {
        return predicate == null 
            ? await _dbSet.AsNoTracking().CountAsync() 
            : await _dbSet.AsNoTracking().CountAsync(predicate);
    }

    public virtual async Task<(IEnumerable<T> Items, int TotalCount)> FindPagedAsync<TKey>(
        Expression<Func<T, bool>> predicate,
        Expression<Func<T, TKey>> orderBy,
        int page, int pageSize,
        bool descending = false)
    {
        var query = _dbSet.Where(predicate).AsNoTracking();
        var totalCount = await query.CountAsync();
        var ordered = descending
            ? query.OrderByDescending(orderBy)
            : query.OrderBy(orderBy);
        var items = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
        return (items, totalCount);
    }
}
