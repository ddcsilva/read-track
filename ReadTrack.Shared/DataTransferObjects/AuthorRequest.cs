using System.ComponentModel.DataAnnotations;

namespace ReadTrack.Shared.DataTransferObjects;

public sealed class AuthorRequest
{
    [Required, MaxLength(60)]
    public required string Name { get; init; }

    [Required, MaxLength(60)]
    public required string MainGenre { get; init; }

    [MaxLength(500)]
    public string? WritingStyle { get; init; }
}
