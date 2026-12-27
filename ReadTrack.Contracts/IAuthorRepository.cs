using ReadTrack.Entities.Models;

namespace ReadTrack.Contracts;

public interface IAuthorRepository : IRepositoryBase<Author>
{
    Task<List<Author>> ListAsync(int offset, int limit, CancellationToken ct);
    Task<bool> ExistsAsync(Guid id, CancellationToken ct);
    Task<bool> DeleteIfEmptyAsync(Guid id, CancellationToken ct);
}
