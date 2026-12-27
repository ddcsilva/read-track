namespace ReadTrack.Contracts;

public interface IRepositoryBase<T> where T : class
{
    ValueTask<T?> FindAsync(Guid id, CancellationToken ct);
    void Add(T entity);
    Task SaveAsync(CancellationToken ct);
}
