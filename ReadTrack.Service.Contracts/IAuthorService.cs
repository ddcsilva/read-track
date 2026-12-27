using ReadTrack.Shared.DataTransferObjects;

namespace ReadTrack.Service.Contracts;

public interface IAuthorService
{
    Task<List<AuthorDto>> ListAsync(PageQuery page, CancellationToken ct);
    Task<AuthorDto> GetAsync(Guid id, CancellationToken ct);
    Task<AuthorDto> CreateAsync(AuthorRequest request, CancellationToken ct);
    Task UpdateAsync(Guid id, AuthorRequest request, CancellationToken ct);
    Task DeleteAsync(Guid id, CancellationToken ct);
}
