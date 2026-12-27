using ReadTrack.Contracts;
using ReadTrack.Entities.Models;
using ReadTrack.Service.Contracts;
using ReadTrack.Shared.DataTransferObjects;

namespace ReadTrack.Service;

public sealed class BookService(IBookRepository books, IAuthorRepository authors) : IBookService
{
    public async Task<List<BookDto>> ListAsync(Guid? authorId, PageQuery page, CancellationToken ct)
    {
        var items = await books.ListAsync(authorId, page.GetOffset(), page.PageSize, ct);
        return items.ConvertAll(ToDto);
    }

    public async Task<BookDto> GetAsync(Guid id, CancellationToken ct) =>
        ToDto(await FindAsync(id, ct));

    public async Task<BookDto> CreateAsync(BookRequest request, CancellationToken ct)
    {
        await RequireAuthorAsync(request.AuthorId, ct);
        var book = new Book
        {
            Title = request.Title.Trim(),
            PageCount = request.PageCount,
            Genre = request.Genre.Trim(),
            AuthorId = request.AuthorId
        };

        books.Add(book);
        await books.SaveAsync(ct);
        return ToDto(book);
    }

    public async Task UpdateAsync(Guid id, BookRequest request, CancellationToken ct)
    {
        var book = await FindAsync(id, ct);
        await RequireAuthorAsync(request.AuthorId, ct);
        book.Title = request.Title.Trim();
        book.PageCount = request.PageCount;
        book.Genre = request.Genre.Trim();
        book.AuthorId = request.AuthorId;
        await books.SaveAsync(ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        if (!await books.DeleteAsync(id, ct))
            throw new NotFoundException("Livro não encontrado.");
    }

    private async Task RequireAuthorAsync(Guid id, CancellationToken ct)
    {
        if (!await authors.ExistsAsync(id, ct))
            throw new NotFoundException("Autor não encontrado.");
    }

    private async Task<Book> FindAsync(Guid id, CancellationToken ct) =>
        await books.FindAsync(id, ct) ?? throw new NotFoundException("Livro não encontrado.");

    private static BookDto ToDto(Book book) =>
        new(book.Id, book.Title, book.PageCount, book.Genre, book.AuthorId);
}
