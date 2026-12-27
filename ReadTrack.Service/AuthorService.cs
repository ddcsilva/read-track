using ReadTrack.Contracts;
using ReadTrack.Entities.Models;
using ReadTrack.Service.Contracts;
using ReadTrack.Shared.DataTransferObjects;

namespace ReadTrack.Service;

public sealed class AuthorService(IAuthorRepository authors) : IAuthorService
{
    public async Task<List<AuthorDto>> ListAsync(PageQuery page, CancellationToken ct)
    {
        var items = await authors.ListAsync(page.GetOffset(), page.PageSize, ct);
        return items.ConvertAll(ToDto);
    }

    public async Task<AuthorDto> GetAsync(Guid id, CancellationToken ct) =>
        ToDto(await FindAsync(id, ct));

    public async Task<AuthorDto> CreateAsync(AuthorRequest request, CancellationToken ct)
    {
        var author = new Author
        {
            Name = request.Name.Trim(),
            MainGenre = request.MainGenre.Trim(),
            WritingStyle = request.WritingStyle?.Trim()
        };

        authors.Add(author);
        await authors.SaveAsync(ct);
        return ToDto(author);
    }

    public async Task UpdateAsync(Guid id, AuthorRequest request, CancellationToken ct)
    {
        var author = await FindAsync(id, ct);
        author.Name = request.Name.Trim();
        author.MainGenre = request.MainGenre.Trim();
        author.WritingStyle = request.WritingStyle?.Trim();
        await authors.SaveAsync(ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        if (await authors.DeleteIfEmptyAsync(id, ct))
            return;

        if (await authors.ExistsAsync(id, ct))
            throw new AuthorHasBooksException();

        throw new NotFoundException("Autor não encontrado.");
    }

    private async Task<Author> FindAsync(Guid id, CancellationToken ct) =>
        await authors.FindAsync(id, ct) ?? throw new NotFoundException("Autor não encontrado.");

    private static AuthorDto ToDto(Author author) =>
        new(author.Id, author.Name, author.MainGenre, author.WritingStyle);
}
