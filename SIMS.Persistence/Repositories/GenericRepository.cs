using Microsoft.EntityFrameworkCore;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;
using SIMS.Persistence.Data;
using System.Linq.Expressions;

namespace SIMS.Persistence.Repositories;

public class GenericRepository<T> : IGenericRepository<T> where T : class
{
    protected readonly ApplicationDbContext _context;
    protected readonly DbSet<T> _dbSet;

    public GenericRepository(ApplicationDbContext context)
    {
        _context = context;
        _dbSet = context.Set<T>();
    }

    public async Task<T?> GetByIdAsync(Guid id)
    {
        var entity = await _dbSet.FindAsync(id);

        // Respect soft-delete: hidden rows must not be returned.
        if (entity is BaseEntity baseEntity && baseEntity.IsDeleted) return null;

        return entity;
    }

    public async Task<IEnumerable<T>> GetAllAsync()
    {
        // Soft-delete is applied at the repository layer so that business logic can still see
        // rows linked to soft-deleted entities (e.g. enrollments of a removed student).
        if (typeof(BaseEntity).IsAssignableFrom(typeof(T)))
        {
            return await _dbSet
                .Cast<BaseEntity>()
                .Where(e => !e.IsDeleted)
                .Cast<T>()
                .ToListAsync();
        }

        return await _dbSet.ToListAsync();
    }

    public async Task<IEnumerable<T>> FindAsync(Expression<Func<T, bool>> expression)
    {
        var query = _dbSet.Where(expression);

        if (typeof(BaseEntity).IsAssignableFrom(typeof(T)))
        {
            query = query.Cast<BaseEntity>().Where(e => !e.IsDeleted).Cast<T>();
        }

        return await query.ToListAsync();
    }

    public async Task AddAsync(T entity)
    {
        await _dbSet.AddAsync(entity);
    }

    public async Task AddRangeAsync(IEnumerable<T> entities)
    {
        await _dbSet.AddRangeAsync(entities);
    }

    public void Update(T entity)
    {
        _dbSet.Update(entity);
    }

    public void Remove(T entity)
    {
        _dbSet.Remove(entity);
    }

    public void RemoveRange(IEnumerable<T> entities)
    {
        _dbSet.RemoveRange(entities);
    }

    public async Task SoftDeleteAsync(T entity)
    {
        if (entity is BaseEntity baseEntity)
        {
            baseEntity.IsDeleted = true;
            baseEntity.UpdatedAt = DateTime.UtcNow;
            _dbSet.Update(entity);
        }
        else
        {
            _dbSet.Remove(entity);
        }
        await Task.CompletedTask;
    }

    public async Task SoftDeleteRangeAsync(IEnumerable<T> entities)
    {
        foreach (var entity in entities)
        {
            if (entity is BaseEntity baseEntity)
            {
                baseEntity.IsDeleted = true;
                baseEntity.UpdatedAt = DateTime.UtcNow;
                _dbSet.Update(entity);
            }
        }
        await Task.CompletedTask;
    }
}
