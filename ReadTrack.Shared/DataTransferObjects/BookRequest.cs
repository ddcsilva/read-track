using System.ComponentModel.DataAnnotations;

namespace ReadTrack.Shared.DataTransferObjects;

public sealed class BookRequest
{
    [Required, MaxLength(30)]
    public required string Title { get; init; }

    [Range(1, int.MaxValue)]
    public int PageCount { get; init; }

    [Required, MaxLength(20)]
    public required string Genre { get; init; }

    public required Guid AuthorId { get; init; }
}
