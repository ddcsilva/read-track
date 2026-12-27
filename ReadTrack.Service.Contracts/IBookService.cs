using ReadTrack.Shared.DataTransferObjects;

namespace ReadTrack.Service.Contracts;

public interface IBookService
{
    Task<List<BookDto>> ListAsync(Guid? authorId, PageQuery page, CancellationToken ct);
    Task<BookDto> GetAsync(Guid id, CancellationToken ct);
    Task<BookDto> CreateAsync(BookRequest request, CancellationToken ct);
    Task UpdateAsync(Guid id, BookRequest request, CancellationToken ct);
    Task DeleteAsync(Guid id, CancellationToken ct);
}
