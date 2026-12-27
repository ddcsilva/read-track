using Microsoft.EntityFrameworkCore;
using ReadTrack.Contracts;
using ReadTrack.Entities.Models;

namespace ReadTrack.Repository;

public sealed class AuthorRepository(RepositoryContext context) : RepositoryBase<Author>(context), IAuthorRepository
{
    public Task<List<Author>> ListAsync(int offset, int limit, CancellationToken ct) =>
        Items.AsNoTracking().OrderBy(a => a.Name).ThenBy(a => a.Id)
            .Skip(offset).Take(limit).ToListAsync(ct);

    public Task<bool> ExistsAsync(Guid id, CancellationToken ct) =>
        Items.AnyAsync(a => a.Id == id, ct);

    // Keep the check in the DELETE statement to avoid cascading a concurrent book insertion.
    public async Task<bool> DeleteIfEmptyAsync(Guid id, CancellationToken ct) =>
        await Items.Where(a => a.Id == id && !a.Books.Any()).ExecuteDeleteAsync(ct) == 1;
}
