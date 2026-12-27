using Microsoft.EntityFrameworkCore;
using ReadTrack.Contracts;
using ReadTrack.Entities.Models;

namespace ReadTrack.Repository;

public sealed class BookRepository(RepositoryContext context) : RepositoryBase<Book>(context), IBookRepository
{
    public Task<List<Book>> ListAsync(Guid? authorId, int offset, int limit, CancellationToken ct)
    {
        var books = Items.AsNoTracking();
        if (authorId.HasValue)
            books = books.Where(b => b.AuthorId == authorId.Value);

        return books.OrderBy(b => b.Title).ThenBy(b => b.Id)
            .Skip(offset).Take(limit).ToListAsync(ct);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct) =>
        await Items.Where(b => b.Id == id).ExecuteDeleteAsync(ct) == 1;
}
