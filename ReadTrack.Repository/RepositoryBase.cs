using Microsoft.EntityFrameworkCore;
using ReadTrack.Contracts;

namespace ReadTrack.Repository;

public abstract class RepositoryBase<T>(RepositoryContext context) : IRepositoryBase<T> where T : class
{
    protected DbSet<T> Items => context.Set<T>();

    public ValueTask<T?> FindAsync(Guid id, CancellationToken ct) => Items.FindAsync([id], ct);
    public void Add(T entity) => Items.Add(entity);
    public Task SaveAsync(CancellationToken ct) => context.SaveChangesAsync(ct);
}
