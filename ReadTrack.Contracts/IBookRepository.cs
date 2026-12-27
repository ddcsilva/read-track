using ReadTrack.Entities.Models;

namespace ReadTrack.Contracts;

public interface IBookRepository : IRepositoryBase<Book>
{
    Task<List<Book>> ListAsync(Guid? authorId, int offset, int limit, CancellationToken ct);
    Task<bool> DeleteAsync(Guid id, CancellationToken ct);
}
