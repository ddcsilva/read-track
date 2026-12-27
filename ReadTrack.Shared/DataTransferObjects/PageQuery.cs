using System.ComponentModel.DataAnnotations;

namespace ReadTrack.Shared.DataTransferObjects;

public sealed class PageQuery
{
    [Range(1, 1_000_000)]
    public int Page { get; init; } = 1;

    [Range(1, 100)]
    public int PageSize { get; init; } = 20;

    public int GetOffset() => (Page - 1) * PageSize;
}
